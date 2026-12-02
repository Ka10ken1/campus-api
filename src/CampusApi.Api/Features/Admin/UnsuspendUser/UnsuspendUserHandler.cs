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

        var suspendedAt = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == command.UserId && x.DeletedOn == null)
            .Select(x => x.SuspendedAt)
            .SingleOrDefaultAsync(cancellationToken);

        if (suspendedAt is null)
        {
            var exists = await dbContext.Users.IgnoreQueryFilters().AnyAsync(x => x.Id == command.UserId && x.DeletedOn == null, cancellationToken);

            if (!exists)
            {
                EntityNotFoundException.Throw(nameof(User), command.UserId);
            }

            throw new ConflictException("This user isn't suspended.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == command.UserId)
            .ExecuteUpdateAsync(x => x
                .SetProperty(u => u.SuspendedAt, (DateTimeOffset?)null)
                .SetProperty(u => u.IsDeactivated, false), cancellationToken);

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
