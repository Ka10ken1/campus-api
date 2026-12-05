using CampusApi.Data.Enums.Users;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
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
            var status = await dbContext.Users
                .IgnoreQueryFilters()
                .Where(x => x.Id == login.UserId)
                .Select(x => x.StatusId)
                .SingleAsync(cancellationToken);

            // Signing in again reactivates a deactivated account, or restores a deleted one that hasn't been erased yet.
            if (status == UserStatusEnum.PendingDeletion)
            {
                status = await RestoreDeletedAccountAsync(login.UserId, now, cancellationToken);
            }
            else if (status == UserStatusEnum.Deactivated)
            {
                await ReactivateAccountAsync(login.UserId, now, cancellationToken);
            }

            if (status == UserStatusEnum.Suspended)
            {
                throw new ForbiddenException("This account has been suspended.");
            }

            login.LastLoginAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await tokenService.CreateTokensAsync(login.UserId, cancellationToken);
    }

    private async Task ReactivateAccountAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var reactivated = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == userId && x.StatusId == UserStatusEnum.Deactivated)
            .ExecuteUpdateAsync(x => x.SetProperty(u => u.StatusId, UserStatusEnum.Active), cancellationToken);

        if (reactivated > 0)
        {
            dbContext.UserStatusHistories.Add(new UserStatusHistory
            {
                UserId = userId,
                StatusId = UserStatusEnum.Active,
                ChangedByUserId = userId,
                CreatedAt = now
            });

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<UserStatusEnum> RestoreDeletedAccountAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var history = await dbContext.UserStatusHistories
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new { x.StatusId, x.CreatedAt })
            .Take(2)
            .ToListAsync(cancellationToken);

        var deletedAt = history[0].CreatedAt;
        var restoredStatus = history.Count > 1 && history[1].StatusId == UserStatusEnum.Suspended ? UserStatusEnum.Suspended : UserStatusEnum.Active;

        // Waits on the cleanup job's row lock, so an account is either restored or erased, never both.
        var restored = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == userId && x.StatusId == UserStatusEnum.PendingDeletion)
            .ExecuteUpdateAsync(x => x.SetProperty(u => u.StatusId, restoredStatus), cancellationToken);

        if (restored == 0)
        {
            throw new ConflictException("This account has just been deleted. Sign in again to create a new account.");
        }

        dbContext.UserStatusHistories.Add(new UserStatusHistory
        {
            UserId = userId,
            StatusId = restoredStatus,
            ChangedByUserId = userId,
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        // An address someone else verified during the grace period stays theirs.
        await dbContext.UniversityEmails
            .IgnoreQueryFilters()
            .Where(x => x.UserId == userId
                && x.DeletedAt == deletedAt
                && !(x.VerifiedAt != null && dbContext.UniversityEmails.Any(o => o.NormalizedEmail == x.NormalizedEmail
                    && o.UserId != userId
                    && o.VerifiedAt != null
                    && o.DeletedAt == null)))
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.DeletedAt, (DateTimeOffset?)null), cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return restoredStatus;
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
            CreatedAt = now,
            StatusHistory =
            [
                new UserStatusHistory
                {
                    StatusId = UserStatusEnum.Active,
                    CreatedAt = now
                }
            ]
        };
    }
}
