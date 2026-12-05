using CampusApi.Data.Enums.Users;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Moderation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Admin.UnsuspendUser;

public class UnsuspendUserHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<UnsuspendUserCommand, Unit>
{
    public async Task<Unit> Handle(UnsuspendUserCommand command, CancellationToken cancellationToken)
    {
        var adminId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var status = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == command.UserId && x.StatusId != UserStatusEnum.PendingDeletion && x.StatusId != UserStatusEnum.Erased)
            .Select(x => (UserStatusEnum?)x.StatusId)
            .SingleOrDefaultAsync(cancellationToken);

        if (status is null)
        {
            EntityNotFoundException.Throw(nameof(User), command.UserId);
        }

        if (status != UserStatusEnum.Suspended)
        {
            throw new ConflictException("This user isn't suspended.");
        }

        // A restore after deletion counts as signing in again, so only an untouched deactivation is kept.
        var previous = await dbContext.UserStatusHistories
            .Where(x => x.UserId == command.UserId && x.StatusId != UserStatusEnum.Suspended)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => (UserStatusEnum?)x.StatusId)
            .FirstOrDefaultAsync(cancellationToken);

        var restoredStatus = previous == UserStatusEnum.Deactivated ? UserStatusEnum.Deactivated : UserStatusEnum.Active;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == command.UserId)
            .ExecuteUpdateAsync(x => x.SetProperty(u => u.StatusId, restoredStatus), cancellationToken);

        dbContext.UserStatusHistories.Add(new UserStatusHistory
        {
            UserId = command.UserId,
            StatusId = restoredStatus,
            ChangedByUserId = adminId,
            CreatedAt = now
        });

        dbContext.AdminActions.Add(new AdminAction
        {
            Id = Guid.CreateVersion7(now),
            AdminUserId = adminId,
            Type = AdminActionTypeEnum.UnsuspendUser,
            TargetUserId = command.UserId,
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
