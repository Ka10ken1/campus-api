namespace CampusApi.Api.Features.CalendarEvents.Dtos;

public record CalendarEventResponse
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public string? Notes { get; init; }
    public string? Location { get; init; }
    public required DateTimeOffset StartsAt { get; init; }
    public required DateTimeOffset EndsAt { get; init; }
    public required bool IsAllDay { get; init; }
    public int? ReminderMinutesBefore { get; init; }
    public Guid? StudySessionId { get; init; }
}
