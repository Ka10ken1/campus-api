using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.CalendarEvents.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Calendar;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.CalendarEvents.Shared;

namespace CampusApi.Api.Features.CalendarEvents.CreateCalendarEvent;

public class CreateCalendarEventHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<CreateCalendarEventCommand, CalendarEventResponse>
{
    public async Task<CalendarEventResponse> Handle(CreateCalendarEventCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var data = CalendarEventRules.Validate(
            command.Title,
            command.Notes,
            command.Location,
            command.StartsAt,
            command.EndsAt,
            command.IsAllDay,
            command.ReminderMinutesBefore);

        var upcoming = await dbContext.CalendarEvents
            .CountAsync(x => x.OwnerUserId == userId && x.EndsAt > now, cancellationToken);

        if (upcoming >= CalendarLimits.MaxUpcomingEvents)
        {
            throw new BadRequestException($"You can have at most {CalendarLimits.MaxUpcomingEvents} upcoming events.");
        }

        var calendarEvent = new CalendarEvent
        {
            Id = Guid.NewGuid(),
            OwnerUserId = userId,
            Title = data.Title,
            Notes = data.Notes,
            Location = data.Location,
            StartsAt = data.StartsAt,
            EndsAt = data.EndsAt,
            IsAllDay = data.IsAllDay,
            ReminderMinutesBefore = data.ReminderMinutesBefore,
            RemindAt = CalendarEventRules.RemindAt(data.StartsAt, data.ReminderMinutesBefore),
            CreatedAt = now
        };

        dbContext.CalendarEvents.Add(calendarEvent);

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
