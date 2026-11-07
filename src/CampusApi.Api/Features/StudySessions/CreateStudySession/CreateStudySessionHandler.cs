using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations;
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
    IMessagingPolicy messagingPolicy
) : ICommandHandler<CreateStudySessionCommand, Guid>
{
    public async Task<Guid> Handle(CreateStudySessionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var data = StudySessionRules.Validate(command.Title, command.Location, command.OnlineUrl, command.StartsAt, command.EndsAt, now);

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
                new StudySessionParticipant { UserId = userId, Status = RsvpStatus.Going, RespondedAt = now }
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

        return session.Id;
    }
}
