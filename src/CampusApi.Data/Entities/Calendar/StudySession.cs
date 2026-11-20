using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Users;

namespace CampusApi.Data.Entities.Calendar;

public class StudySession
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }
    public Conversation? Conversation { get; set; }

    public Guid CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }

    public required string Title { get; set; }
    public string? Location { get; set; }
    public string? OnlineUrl { get; set; }

    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }

    public DateTimeOffset? CanceledAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<StudySessionParticipant> Participants { get; set; } = [];
    public ICollection<CalendarEvent> CalendarEvents { get; set; } = [];
}
