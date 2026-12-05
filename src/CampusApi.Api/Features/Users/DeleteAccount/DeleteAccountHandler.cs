using CampusApi.Data.Enums.Users;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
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
            .IgnoreQueryFilters()
            .Where(x => x.Id == userId && (x.StatusId == UserStatusEnum.Active || x.StatusId == UserStatusEnum.Suspended))
            .ExecuteUpdateAsync(x => x.SetProperty(u => u.StatusId, UserStatusEnum.PendingDeletion), cancellationToken);

        if (deleted == 0)
        {
            EntityNotFoundException.Throw(nameof(User), userId);
        }

        await dbContext.UniversityEmails
            .Where(x => x.UserId == userId)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.DeletedAt, now), cancellationToken);

        await dbContext.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(t => t.RevokedAt, now), cancellationToken);

        dbContext.UserStatusHistories.Add(new UserStatusHistory
        {
            UserId = userId,
            StatusId = UserStatusEnum.PendingDeletion,
            ChangedByUserId = userId,
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
