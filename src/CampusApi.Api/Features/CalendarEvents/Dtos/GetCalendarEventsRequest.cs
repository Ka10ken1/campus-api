namespace CampusApi.Api.Features.CalendarEvents.Dtos;

public record GetCalendarEventsRequest
{
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
