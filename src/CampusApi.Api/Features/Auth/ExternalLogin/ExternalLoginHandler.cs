using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Auth.External;
using CampusApi.Api.Features.Auth.Tokens;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Auth.ExternalLogin;

public class ExternalLoginHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ITokenService tokenService,
    IEnumerable<IExternalTokenValidator> validators
) : ICommandHandler<ExternalLoginCommand, AuthTokens>
{
    private const int DisplayNameMaxLength = 100;

    public async Task<AuthTokens> Handle(ExternalLoginCommand command, CancellationToken cancellationToken)
    {
        var validator = validators.SingleOrDefault(x => x.Provider == command.Provider);

        if (validator is null)
        {
            throw new BadRequestException($"Provider '{command.Provider}' is not supported.");
        }

        var identity = await validator.ValidateAsync(command.IdToken, cancellationToken);

        if (identity is null)
        {
            throw new UnauthorizedException("Invalid external token.");
        }

        if (string.IsNullOrWhiteSpace(identity.Email) || !identity.EmailVerified)
        {
            throw new UnauthorizedException("Email not verified.");
        }

        var now = timeProvider.GetUtcNow();

        var login = await dbContext.ExternalLogins
            .SingleOrDefaultAsync(x => x.Provider == command.Provider && x.Subject == identity.Subject, cancellationToken);

        if (login is null)
        {
            login = new Data.Entities.Auth.ExternalLogin
            {
                Id = Guid.NewGuid(),
                User = CreateUser(identity, now),
                Provider = command.Provider,
                Subject = identity.Subject,
                CreatedAt = now,
                LastLoginAt = now
            };

            dbContext.ExternalLogins.Add(login);
        }
        else
        {
            var account = await dbContext.Users
                .IgnoreQueryFilters()
                .Where(x => x.Id == login.UserId)
                .Select(x => new { x.SuspendedAt, x.DeletedOn })
                .SingleAsync(cancellationToken);

            if (account.SuspendedAt is not null)
            {
                throw new ForbiddenException("This account has been suspended.");
            }

            // Signing in again reactivates a deactivated account, or restores a deleted one that hasn't been erased yet.
            if (account.DeletedOn is { } deletedOn)
            {
                await RestoreDeletedAccountAsync(login.UserId, deletedOn, cancellationToken);
            }
            else
            {
                await dbContext.Users
                    .IgnoreQueryFilters()
                    .Where(x => x.Id == login.UserId && x.IsDeactivated)
                    .ExecuteUpdateAsync(x => x.SetProperty(u => u.IsDeactivated, false), cancellationToken);
            }

            login.LastLoginAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await tokenService.CreateTokensAsync(login.UserId, cancellationToken);
    }

    private async Task RestoreDeletedAccountAsync(Guid userId, DateTimeOffset deletedOn, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Waits on the cleanup job's row lock, so an account is either restored or erased, never both.
        var restored = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == userId && x.DeletedOn == deletedOn && x.ErasedAt == null)
            .ExecuteUpdateAsync(x => x
                .SetProperty(u => u.DeletedOn, (DateTimeOffset?)null)
                .SetProperty(u => u.IsDeactivated, false), cancellationToken);

        if (restored == 0)
        {
            throw new ConflictException("This account has just been deleted. Sign in again to create a new account.");
        }

        // An address someone else verified during the grace period stays theirs.
        await dbContext.UniversityEmails
            .IgnoreQueryFilters()
            .Where(x => x.UserId == userId
                && x.DeletedOn == deletedOn
                && !(x.VerifiedAt != null && dbContext.UniversityEmails.Any(o => o.NormalizedEmail == x.NormalizedEmail
                    && o.UserId != userId
                    && o.VerifiedAt != null
                    && o.DeletedOn == null)))
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.DeletedOn, (DateTimeOffset?)null), cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static User CreateUser(ExternalIdentity identity, DateTimeOffset now)
    {
        var displayName = string.IsNullOrWhiteSpace(identity.Name) ? "Student" : identity.Name.Trim();

        if (displayName.Length > DisplayNameMaxLength)
        {
            displayName = displayName[..DisplayNameMaxLength];
        }

        return new User
        {
            Id = Guid.NewGuid(),
            MediaStoreId = Guid.NewGuid(),
            DisplayName = displayName,
            Email = identity.Email,
            EmailVerified = identity.EmailVerified,
            AvatarUrl = identity.PictureUrl,
            CreatedAt = now
        };
    }
}
