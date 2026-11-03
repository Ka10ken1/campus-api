using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.UniversityEmails.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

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

        var code = command.Code.Trim();

        if (code.Length != VerificationCode.Length
            || !VerificationCode.Matches(universityEmail.VerificationCodeHash, universityEmail.Id, code))
        {
            universityEmail.VerificationAttempts++;

            await dbContext.SaveChangesAsync(cancellationToken);

            throw new BadRequestException("The verification code is invalid or has expired.");
        }

        universityEmail.VerifiedAt = now;
        universityEmail.VerificationCodeHash = null;
        universityEmail.CodeExpiresAt = null;
        universityEmail.VerificationAttempts = 0;

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UniversityEmailResponse
        {
            Id = universityEmail.Id,
            Email = universityEmail.Email,
            UniversityName = universityEmail.University!.Name,
            IsVerified = true
        };
    }
}
