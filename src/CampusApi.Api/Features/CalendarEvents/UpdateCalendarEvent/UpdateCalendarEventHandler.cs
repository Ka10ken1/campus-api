using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.CalendarEvents.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Calendar;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.CalendarEvents.Shared;

namespace CampusApi.Api.Features.CalendarEvents.UpdateCalendarEvent;

public class UpdateCalendarEventHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : ICommandHandler<UpdateCalendarEventCommand, CalendarEventResponse>
{
    public async Task<CalendarEventResponse> Handle(UpdateCalendarEventCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var data = CalendarEventRules.Validate(
            command.Title,
            command.Notes,
            command.Location,
            command.StartsAt,
            command.EndsAt,
            command.IsAllDay,
            command.ReminderMinutesBefore);

        var calendarEvent = await dbContext.CalendarEvents
            .SingleOrDefaultAsync(x => x.Id == command.EventId && x.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(calendarEvent, nameof(CalendarEvent), command.EventId);

        if (calendarEvent.StudySessionId is not null)
        {
            throw new ConflictException("This event belongs to a study session. Change the session or your RSVP instead.");
        }

        calendarEvent.Title = data.Title;
        calendarEvent.Notes = data.Notes;
        calendarEvent.Location = data.Location;
        calendarEvent.StartsAt = data.StartsAt;
        calendarEvent.EndsAt = data.EndsAt;
        calendarEvent.IsAllDay = data.IsAllDay;
        calendarEvent.ReminderMinutesBefore = data.ReminderMinutesBefore;
        calendarEvent.RemindAt = CalendarEventRules.RemindAt(data.StartsAt, data.ReminderMinutesBefore);
        calendarEvent.ReminderSentAt = null;

        await dbContext.SaveChangesAsync(cancellationToken);

        return new CalendarEventResponse
        {
            Id = calendarEvent.Id,
            Title = calendarEvent.Title,
            Notes = calendarEvent.Notes,
            Location = calendarEvent.Location,
            StartsAt = calendarEvent.StartsAt,
            EndsAt = calendarEvent.EndsAt,
            IsAllDay = calendarEvent.IsAllDay,
            ReminderMinutesBefore = calendarEvent.ReminderMinutesBefore
        };
    }
}
