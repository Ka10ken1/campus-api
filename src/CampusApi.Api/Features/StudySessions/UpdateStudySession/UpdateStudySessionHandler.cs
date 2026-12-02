using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Calendar;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.CalendarEvents.Shared;
using CampusApi.Api.Features.StudySessions.Shared;

namespace CampusApi.Api.Features.StudySessions.UpdateStudySession;

public class UpdateStudySessionHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<UpdateStudySessionCommand, Unit>
{
    public async Task<Unit> Handle(UpdateStudySessionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var data = StudySessionRules.Validate(command.Title, command.Location, command.OnlineUrl, command.StartsAt, command.EndsAt, now);

        var session = await dbContext.StudySessions
            .SingleOrDefaultAsync(x => x.Id == command.SessionId && (x.Conversation!.Participants.Any(p => p.UserId == userId) || x.Participants.Any(p => p.UserId == userId)), cancellationToken);

        EntityNotFoundException.ThrowIfNull(session, nameof(StudySession), command.SessionId);

        if (session.CreatedByUserId != userId)
        {
            throw new ForbiddenException("Only the person who created the session can change it.");
        }

        if (session.CanceledAt is not null || session.EndsAt <= now)
        {
            throw new ConflictException("This session can no longer be changed.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        session.Title = data.Title;
        session.Location = data.Location;
        session.OnlineUrl = data.OnlineUrl;
        session.StartsAt = data.StartsAt;
        session.EndsAt = data.EndsAt;

        await dbContext.SaveChangesAsync(cancellationToken);

        var eventLocation = data.Location ?? data.OnlineUrl;
        var remindAt = CalendarEventRules.RemindAt(data.StartsAt, StudySessionLimits.DefaultReminderMinutes);

        await dbContext.CalendarEvents
            .Where(x => x.StudySessionId == session.Id)
            .ExecuteUpdateAsync(x => x
                .SetProperty(e => e.Title, data.Title)
                .SetProperty(e => e.Location, eventLocation)
                .SetProperty(e => e.StartsAt, data.StartsAt)
                .SetProperty(e => e.EndsAt, data.EndsAt)
                .SetProperty(e => e.ReminderMinutesBefore, StudySessionLimits.DefaultReminderMinutes)
                .SetProperty(e => e.RemindAt, remindAt)
                .SetProperty(e => e.ReminderSentAt, (DateTimeOffset?)null), cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
