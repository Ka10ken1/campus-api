using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.UniversityEmails.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Universities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using CampusApi.Api.Features.UniversityEmails.Shared;

namespace CampusApi.Api.Features.UniversityEmails.VerifyUniversityEmail;

public class VerifyUniversityEmailHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IOptions<UniversityEmailOptions> options
) : ICommandHandler<VerifyUniversityEmailCommand, UniversityEmailResponse>
{
    public async Task<UniversityEmailResponse> Handle(VerifyUniversityEmailCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();
        var maxAttempts = options.Value.MaxVerificationAttempts;

        var universityEmail = await dbContext.UniversityEmails
            .Include(x => x.University)
            .SingleOrDefaultAsync(x => x.Id == command.UniversityEmailId && x.UserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(universityEmail, nameof(UniversityEmail), command.UniversityEmailId);

        if (universityEmail.VerifiedAt is not null)
        {
            throw new ConflictException("This university email is already verified.");
        }

        if (universityEmail.VerificationCodeHash is null
            || universityEmail.CodeExpiresAt is null
            || universityEmail.CodeExpiresAt <= now)
        {
            throw new BadRequestException("The verification code is invalid or has expired.");
        }

        if (universityEmail.VerificationAttempts >= maxAttempts)
        {
            throw new TooManyRequestsException("Too many incorrect attempts. Please request a new code.");
        }

        var codeHash = universityEmail.VerificationCodeHash;

        var claimed = await dbContext.UniversityEmails
            .Where(x => x.Id == universityEmail.Id && x.VerifiedAt == null && x.VerificationAttempts < maxAttempts)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.VerificationAttempts, e => e.VerificationAttempts + 1), cancellationToken);

        if (claimed == 0)
        {
            throw new TooManyRequestsException("Too many incorrect attempts. Please request a new code.");
        }

        var code = command.Code.Trim();

        if (code.Length != VerificationCode.Length
            || !VerificationCode.Matches(codeHash, universityEmail.Id, code))
        {
            throw new BadRequestException("The verification code is invalid or has expired.");
        }

        int verified;

        try
        {
            verified = await dbContext.UniversityEmails
                .Where(x => x.Id == universityEmail.Id && x.VerifiedAt == null && x.VerificationCodeHash == codeHash)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(e => e.VerifiedAt, now)
                    .SetProperty(e => e.VerificationCodeHash, (string?)null)
                    .SetProperty(e => e.CodeExpiresAt, (DateTimeOffset?)null)
                    .SetProperty(e => e.VerificationAttempts, 0), cancellationToken);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            throw new ConflictException("This university email is already registered.");
        }

        if (verified == 0)
        {
            throw new BadRequestException("The verification code is invalid or has expired.");
        }

        return new UniversityEmailResponse
        {
            Id = universityEmail.Id,
            Email = universityEmail.Email,
            UniversityName = universityEmail.University!.Name,
            IsVerified = true
        };
    }
}
