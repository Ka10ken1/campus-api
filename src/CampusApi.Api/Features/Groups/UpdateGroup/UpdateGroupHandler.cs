using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Groups.UpdateGroup;

public class UpdateGroupHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IChatNotifier chatNotifier
) : ICommandHandler<UpdateGroupCommand, Unit>
{
    public async Task<Unit> Handle(UpdateGroupCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var name = command.Name?.Trim();
        var description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim();

        if (string.IsNullOrEmpty(name))
        {
            throw new BadRequestException("Group name can't be empty.");
        }

        if (name.Length > GroupLimits.NameMaxLength)
        {
            throw new BadRequestException($"Group name must be at most {GroupLimits.NameMaxLength} characters.");
        }

        if (description?.Length > GroupLimits.DescriptionMaxLength)
        {
            throw new BadRequestException($"Description must be at most {GroupLimits.DescriptionMaxLength} characters.");
        }

        var participants = await dbContext.ConversationParticipants
            .Include(x => x.Conversation)
            .Where(x => x.ConversationId == command.GroupId && x.Conversation!.Type == ConversationType.Group)
            .ToListAsync(cancellationToken);

        var me = participants.FirstOrDefault(x => x.UserId == userId);

        EntityNotFoundException.ThrowIfNull(me, nameof(Conversation), command.GroupId);

        if (me.Role != ParticipantRole.Owner)
        {
            throw new ForbiddenException("Only the group owner can do this.");
        }

        me.Conversation!.Name = name;
        me.Conversation.Description = description;

        await dbContext.SaveChangesAsync(cancellationToken);

        await chatNotifier.GroupChangedAsync(participants.Select(x => x.UserId), command.GroupId);

        return Unit.Value;
    }
}
