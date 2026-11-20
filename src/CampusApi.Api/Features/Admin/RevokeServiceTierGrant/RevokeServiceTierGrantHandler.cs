using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Admin.RevokeServiceTierGrant;

public class RevokeServiceTierGrantHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IChatNotifier chatNotifier
) : ICommandHandler<RevokeServiceTierGrantCommand, Unit>
{
    private const int NoteMaxLength = 1000;

    public async Task<Unit> Handle(RevokeServiceTierGrantCommand command, CancellationToken cancellationToken)
    {
        var adminUserId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();
        var note = string.IsNullOrWhiteSpace(command.Note) ? null : command.Note.Trim();

        if (note?.Length > NoteMaxLength)
        {
            throw new BadRequestException($"The note must be at most {NoteMaxLength} characters.");
        }

        var grant = await dbContext.ServiceTierGrants
            .SingleOrDefaultAsync(x => x.Id == command.GrantId && x.UserId == command.UserId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(grant, nameof(ServiceTierGrant), command.GrantId);

        if (grant.Source != ServiceTierGrantSource.Admin)
        {
            throw new ConflictException("This grant comes from a subscription and can't be revoked here.");
        }

        if (grant.RevokedAt is not null)
        {
            throw new ConflictException("This grant was already revoked.");
        }

        if (grant.EndsAt <= now)
        {
            throw new ConflictException("This grant has already ended.");
        }

        grant.RevokedAt = now;
        grant.RevokedByUserId = adminUserId;

        dbContext.AdminActions.Add(new AdminAction
        {
            Id = Guid.CreateVersion7(now),
            AdminUserId = adminUserId,
            Type = AdminActionType.RevokeServiceTier,
            TargetUserId = command.UserId,
            Note = $"{grant.ServiceTierId} grant {grant.Id}{(note is null ? string.Empty : $": {note}")}",
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        await chatNotifier.ServiceTierChangedAsync(command.UserId);

        return Unit.Value;
    }
}
