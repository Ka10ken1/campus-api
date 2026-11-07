namespace CampusApi.Api.Features.CalendarEvents.Dtos;

public record CreateCalendarEventRequest(
    string? Title,
    string? Notes,
    string? Location,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    bool IsAllDay,
    int? ReminderMinutesBefore);
