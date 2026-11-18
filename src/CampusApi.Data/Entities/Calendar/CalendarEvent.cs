using CampusApi.Data.Entities.Users;

namespace CampusApi.Data.Entities.Calendar;

public class CalendarEvent
{
    public Guid Id { get; set; }

    public Guid OwnerUserId { get; set; }
    public User? OwnerUser { get; set; }

    public required string Title { get; set; }
    public string? Notes { get; set; }
    public string? Location { get; set; }

    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }

    public bool IsAllDay { get; set; }
    public int? ReminderMinutesBefore { get; set; }
    public DateTimeOffset? RemindAt { get; set; }
    public DateTimeOffset? ReminderSentAt { get; set; }

    public Guid? StudySessionId { get; set; }
    public StudySession? StudySession { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
