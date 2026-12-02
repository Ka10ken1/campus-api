using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Calendar;
using CampusApi.Data.Enums.Calendar;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.CalendarEvents.Shared;
using CampusApi.Api.Features.StudySessions.Shared;

namespace CampusApi.Api.Features.StudySessions.RespondToStudySession;

public class RespondToStudySessionHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<RespondToStudySessionCommand, Unit>
{
    private const int MaxSaveAttempts = 2;

    public async Task<Unit> Handle(RespondToStudySessionCommand command, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(command.Status) || command.Status == RsvpStatusEnum.Invited)
        {
            throw new BadRequestException("Invalid response.");
        }

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await Save(command, cancellationToken);

                return Unit.Value;
            }
            catch (DbUpdateException e) when (attempt < MaxSaveAttempts && e.IsUniqueViolation())
            {
                dbContext.ChangeTracker.Clear();
            }
        }
    }

    private async Task Save(RespondToStudySessionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var session = await dbContext.StudySessions
            .SingleOrDefaultAsync(x => x.Id == command.SessionId && (x.Conversation!.Participants.Any(p => p.UserId == userId) || x.Participants.Any(p => p.UserId == userId)), cancellationToken);

        EntityNotFoundException.ThrowIfNull(session, nameof(StudySession), command.SessionId);

        if (session.CanceledAt is not null || session.EndsAt <= now)
        {
            throw new ConflictException("This session is no longer open for responses.");
        }

        var participant = await dbContext.StudySessionParticipants
            .SingleOrDefaultAsync(x => x.StudySessionId == session.Id && x.UserId == userId, cancellationToken);

        if (participant is null)
        {
            dbContext.StudySessionParticipants.Add(new StudySessionParticipant
            {
                StudySessionId = session.Id,
                UserId = userId,
                Status = command.Status,
                RespondedAt = now
            });
        }
        else
        {
            participant.Status = command.Status;
            participant.RespondedAt = now;
        }

        var linked = await dbContext.CalendarEvents
            .SingleOrDefaultAsync(x => x.OwnerUserId == userId && x.StudySessionId == session.Id, cancellationToken);

        if (command.Status == RsvpStatusEnum.Declined)
        {
            if (linked is not null)
            {
                dbContext.CalendarEvents.Remove(linked);
            }
        }
        else if (linked is null)
        {
            dbContext.CalendarEvents.Add(new CalendarEvent
            {
                Id = Guid.NewGuid(),
                OwnerUserId = userId,
                Title = session.Title,
                Location = session.Location ?? session.OnlineUrl,
                StartsAt = session.StartsAt,
                EndsAt = session.EndsAt,
                ReminderMinutesBefore = StudySessionLimits.DefaultReminderMinutes,
                RemindAt = CalendarEventRules.RemindAt(session.StartsAt, StudySessionLimits.DefaultReminderMinutes),
                StudySessionId = session.Id,
                CreatedAt = now
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
