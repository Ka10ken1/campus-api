using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.CalendarEvents.Dtos;

namespace CampusApi.Api.Features.CalendarEvents.CreateCalendarEvent;

public record CreateCalendarEventCommand(
    string? Title,
    string? Notes,
    string? Location,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    bool IsAllDay,
    int? ReminderMinutesBefore) : ICommand<CalendarEventResponse>;
