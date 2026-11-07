namespace CampusApi.Api.Features.CalendarEvents.Dtos;

public record UpdateCalendarEventRequest(
    string? Title,
    string? Notes,
    string? Location,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    bool IsAllDay,
    int? ReminderMinutesBefore);
