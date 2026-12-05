using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Common.Validation;
using CampusApi.Data;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Moderation;
using CampusApi.Data.Enums.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Admin.SuspendUser;

public class SuspendUserHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<SuspendUserCommand, Unit>
{
    private const int NoteMaxLength = 1000;

    public async Task<Unit> Handle(SuspendUserCommand command, CancellationToken cancellationToken)
    {
        var adminId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();
        var note = TextRules.Optional(command.Note, "The note", NoteMaxLength);

        if (command.UserId == adminId)
        {
            throw new BadRequestException("You can't suspend yourself.");
        }

        var user = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == command.UserId && x.StatusId != UserStatusEnum.PendingDeletion && x.StatusId != UserStatusEnum.Erased)
            .Select(x => new { x.Role, x.StatusId })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), command.UserId);

        if (user.Role == UserRoleEnum.Admin)
        {
            throw new ForbiddenException("Admins can't be suspended.");
        }

        if (user.StatusId == UserStatusEnum.Suspended)
        {
            throw new ConflictException("This user is already suspended.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == command.UserId)
            .ExecuteUpdateAsync(x => x.SetProperty(u => u.StatusId, UserStatusEnum.Suspended), cancellationToken);

        await dbContext.RefreshTokens
            .Where(x => x.UserId == command.UserId && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(t => t.RevokedAt, now), cancellationToken);

        dbContext.UserStatusHistories.Add(new UserStatusHistory
        {
            UserId = command.UserId,
            StatusId = UserStatusEnum.Suspended,
            ChangedByUserId = adminId,
            CreatedAt = now
        });

        dbContext.AdminActions.Add(new AdminAction
        {
            Id = Guid.CreateVersion7(now),
            AdminUserId = adminId,
            Type = AdminActionTypeEnum.SuspendUser,
            TargetUserId = command.UserId,
            Note = string.IsNullOrEmpty(note) ? null : note,
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
