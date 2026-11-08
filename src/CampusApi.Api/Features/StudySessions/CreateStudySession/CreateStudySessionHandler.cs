using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Push;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Api.Features.StudySessions.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Calendar;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.StudySessions.CreateStudySession;

public class CreateStudySessionHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IMessagingPolicy messagingPolicy,
    IChatNotifier chatNotifier,
    IPushSender pushSender
) : ICommandHandler<CreateStudySessionCommand, Guid>
{
    public async Task<Guid> Handle(CreateStudySessionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var data = StudySessionRules.Validate(command.Title, command.Location, command.OnlineUrl, command.StartsAt, command.EndsAt, now);

        var inviteeIds = (command.InviteeIds ?? []).Where(x => x != userId).Distinct().ToList();

        if (inviteeIds.Count > StudySessionLimits.MaxInvitees)
        {
            throw new BadRequestException($"You can invite at most {StudySessionLimits.MaxInvitees} people.");
        }

        var participant = await dbContext.ConversationParticipants
            .Include(x => x.Conversation)
            .SingleOrDefaultAsync(x => x.ConversationId == command.ConversationId && x.UserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(participant, nameof(Conversation), command.ConversationId);

        if (participant.Conversation!.Type == ConversationType.Direct)
        {
            var recipientIds = await dbContext.ConversationParticipants
                .Where(x => x.ConversationId == command.ConversationId && x.UserId != userId)
                .Select(x => x.UserId)
                .ToListAsync(cancellationToken);

            if (recipientIds is [var recipientId]
                && !await messagingPolicy.CanMessageAsync(userId, recipientId, cancellationToken))
            {
                throw new ForbiddenException("This user doesn't accept messages from you.");
            }
        }

        var upcoming = await dbContext.StudySessions
            .CountAsync(x => x.ConversationId == command.ConversationId && x.CanceledAt == null && x.EndsAt > now, cancellationToken);

        if (upcoming >= StudySessionLimits.MaxUpcomingPerConversation)
        {
            throw new BadRequestException($"A conversation can have at most {StudySessionLimits.MaxUpcomingPerConversation} upcoming sessions.");
        }

        if (inviteeIds.Count > 0)
        {
            var connectedIds = await dbContext.ConnectionRequests
                .Where(x => x.Status == ConnectionRequestStatus.Accepted && (x.RequesterId == userId || x.ReceiverId == userId))
                .Select(x => x.RequesterId == userId ? x.ReceiverId : x.RequesterId)
                .ToListAsync(cancellationToken);

            if (inviteeIds.Any(x => !connectedIds.Contains(x)))
            {
                throw new ForbiddenException("You can only invite people you're connected with.");
            }

            var blocked = await dbContext.BlockedUsers
                .AnyAsync(x => (x.UserId == userId && inviteeIds.Contains(x.BlockedUserId))
                    || (x.BlockedUserId == userId && inviteeIds.Contains(x.UserId)), cancellationToken);

            var activeCount = await dbContext.Users.CountAsync(x => inviteeIds.Contains(x.Id), cancellationToken);

            if (blocked || activeCount != inviteeIds.Count)
            {
                throw new BadRequestException("Some of these people can't be invited.");
            }
        }

        var session = new StudySession
        {
            Id = Guid.NewGuid(),
            ConversationId = command.ConversationId,
            CreatedById = userId,
            Title = data.Title,
            Location = data.Location,
            OnlineUrl = data.OnlineUrl,
            StartsAt = data.StartsAt,
            EndsAt = data.EndsAt,
            CreatedAt = now,
            Participants =
            [
                new StudySessionParticipant { UserId = userId, Status = RsvpStatus.Going, RespondedAt = now },
                ..inviteeIds.Select(x => new StudySessionParticipant { UserId = x, Status = RsvpStatus.Invited, RespondedAt = now })
            ],
            CalendarEvents =
            [
                new CalendarEvent
                {
                    Id = Guid.NewGuid(),
                    OwnerUserId = userId,
                    Title = data.Title,
                    Location = data.Location ?? data.OnlineUrl,
                    StartsAt = data.StartsAt,
                    EndsAt = data.EndsAt,
                    CreatedAt = now
                }
            ]
        };

        dbContext.StudySessions.Add(session);

        await dbContext.SaveChangesAsync(cancellationToken);

        if (inviteeIds.Count > 0)
        {
            await chatNotifier.StudySessionInvitedAsync(inviteeIds, new StudySessionInvitedEvent { SessionId = session.Id });

            var inviterName = await dbContext.Users
                .Where(x => x.Id == userId)
                .Select(x => x.DisplayName)
                .SingleAsync(cancellationToken);

            pushSender.Enqueue(
                inviteeIds,
                new PushMessage(
                    PushChannels.Sessions,
                    "Study session invite",
                    $"{inviterName} invited you to a study session",
                    new Dictionary<string, string>
                    {
                        ["type"] = "study_session",
                        ["sessionId"] = session.Id.ToString(),
                        ["conversationId"] = command.ConversationId.ToString()
                    }));
        }

        return session.Id;
    }
}
