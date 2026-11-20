using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;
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
        var note = command.Note?.Trim();

        if (command.UserId == adminId)
        {
            throw new BadRequestException("You can't suspend yourself.");
        }

        if (note?.Length > NoteMaxLength)
        {
            throw new BadRequestException($"The note must be at most {NoteMaxLength} characters.");
        }

        var user = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == command.UserId && x.DeletedOn == null)
            .Select(x => new { x.Role, x.SuspendedAt })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), command.UserId);

        if (user.Role == UserRole.Admin)
        {
            throw new ForbiddenException("Admins can't be suspended.");
        }

        if (user.SuspendedAt is not null)
        {
            throw new ConflictException("This user is already suspended.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == command.UserId)
            .ExecuteUpdateAsync(x => x
                .SetProperty(u => u.SuspendedAt, now)
                .SetProperty(u => u.IsDeactivated, true), cancellationToken);

        await dbContext.RefreshTokens
            .Where(x => x.UserId == command.UserId && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(t => t.RevokedAt, now), cancellationToken);

        dbContext.AdminActions.Add(new AdminAction
        {
            Id = Guid.CreateVersion7(now),
            AdminUserId = adminId,
            Type = AdminActionType.SuspendUser,
            TargetUserId = command.UserId,
            Note = string.IsNullOrEmpty(note) ? null : note,
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
