using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Groups.CreateGroup;

public class CreateGroupHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IChatNotifier chatNotifier
) : ICommandHandler<CreateGroupCommand, Guid>
{
    public async Task<Guid> Handle(CreateGroupCommand command, CancellationToken cancellationToken)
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

        var memberIds = (command.MemberIds ?? []).Where(x => x != userId).Distinct().ToList();

        if (memberIds.Count == 0)
        {
            throw new BadRequestException("Add at least one member.");
        }

        if (memberIds.Count + 1 > GroupLimits.MaxMembers)
        {
            throw new BadRequestException($"A group can have at most {GroupLimits.MaxMembers} members.");
        }

        var connectedIds = await dbContext.ConnectionRequests
            .Where(x => x.Status == ConnectionRequestStatus.Accepted && (x.RequesterUserId == userId || x.ReceiverUserId == userId))
            .Select(x => x.RequesterUserId == userId ? x.ReceiverUserId : x.RequesterUserId)
            .ToListAsync(cancellationToken);

        if (memberIds.Any(x => !connectedIds.Contains(x)))
        {
            throw new ForbiddenException("You can only add people you're connected with.");
        }

        var activeCount = await dbContext.Users.CountAsync(x => memberIds.Contains(x.Id), cancellationToken);

        if (activeCount != memberIds.Count)
        {
            throw new BadRequestException("Some of these people can't be added.");
        }

        var now = timeProvider.GetUtcNow();

        var conversation = new Conversation
        {
            Id = Guid.CreateVersion7(now),
            Type = ConversationType.Group,
            MediaStoreId = Guid.NewGuid(),
            Name = name,
            Description = description,
            CreatedByUserId = userId,
            CreatedAt = now,
            Participants =
            [
                new ConversationParticipant { UserId = userId, Role = ParticipantRole.Owner, JoinedAt = now },
                ..memberIds.Select(x => new ConversationParticipant { UserId = x, Role = ParticipantRole.Member, JoinedAt = now })
            ]
        };

        dbContext.Conversations.Add(conversation);

        await dbContext.SaveChangesAsync(cancellationToken);

        await chatNotifier.GroupChangedAsync(memberIds, conversation.Id);

        return conversation.Id;
    }
}
