using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.UniversityEmails.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.UniversityEmails.VerifyUniversityEmail;

public class VerifyUniversityEmailHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<VerifyUniversityEmailCommand, UniversityEmailResponse>
{
    public async Task<UniversityEmailResponse> Handle(VerifyUniversityEmailCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();
        var tokenHash = TokenHasher.Hash(command.Token);

        var universityEmail = await dbContext.UniversityEmails
            .Include(x => x.University)
            .SingleOrDefaultAsync(x => x.UserId == userId && x.VerificationTokenHash == tokenHash, cancellationToken);

        if (universityEmail is null || universityEmail.TokenExpiresAt is null || universityEmail.TokenExpiresAt <= now)
        {
            throw new BadRequestException("The verification link is invalid or has expired.");
        }

        universityEmail.VerifiedAt = now;
        universityEmail.VerificationTokenHash = null;
        universityEmail.TokenExpiresAt = null;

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
