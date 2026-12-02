using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Data.Entities.StudyPlans;

public class StudyPlan
{
    public Guid Id { get; set; }

    public Guid OwnerUserId { get; set; }
    public User? OwnerUser { get; set; }

    public Guid MediaStoreId { get; set; }

    public StudyPlanKindEnum Kind { get; set; }

    public required string Title { get; set; }
    public string? Notes { get; set; }

    public DateOnly? ExamDate { get; set; }

    public StudyWeekdaysEnum StudyWeekdays { get; set; }
    public int MinutesPerDay { get; set; }

    public required string TimeZoneId { get; set; }
    public TimeOnly? ReminderTime { get; set; }
    public DateTimeOffset? NextReminderAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<StudyPlanTopic> Topics { get; set; } = [];
    public ICollection<StudyPlanEntry> Entries { get; set; } = [];
}
