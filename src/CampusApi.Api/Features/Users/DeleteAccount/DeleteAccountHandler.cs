using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.DeleteAccount;

public class DeleteAccountHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<DeleteAccountCommand, Unit>
{
    public async Task<Unit> Handle(DeleteAccountCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var deleted = await dbContext.Users
            .Where(x => x.Id == userId)
            .ExecuteUpdateAsync(x => x
                .SetProperty(u => u.IsDeactivated, true)
                .SetProperty(u => u.DeletedOn, now), cancellationToken);

        if (deleted == 0)
        {
            EntityNotFoundException.Throw(nameof(User), userId);
        }

        await dbContext.UniversityEmails
            .Where(x => x.UserId == userId)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.DeletedOn, now), cancellationToken);

        // Without its logins, signing in with the same provider account creates a new user.
        await dbContext.ExternalLogins
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(t => t.RevokedAt, now), cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
