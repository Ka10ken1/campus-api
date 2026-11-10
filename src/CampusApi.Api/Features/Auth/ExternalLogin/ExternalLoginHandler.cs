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
            var suspended = await dbContext.Users
                .IgnoreQueryFilters()
                .AnyAsync(x => x.Id == login.UserId && x.SuspendedAt != null, cancellationToken);

            if (suspended)
            {
                throw new ForbiddenException("This account has been suspended.");
            }

            // Signing in again reactivates a deactivated account.
            await dbContext.Users
                .IgnoreQueryFilters()
                .Where(x => x.Id == login.UserId && x.IsDeactivated && x.DeletedOn == null)
                .ExecuteUpdateAsync(x => x.SetProperty(u => u.IsDeactivated, false), cancellationToken);

            login.LastLoginAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await tokenService.CreateTokensAsync(login.UserId, cancellationToken);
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
