using CampusApi.Data.Enums.StudyPlans;


namespace CampusApi.Data.Entities.StudyPlans;

public class StudyPlanTopic
{
    public Guid Id { get; set; }

    public Guid StudyPlanId { get; set; }
    public StudyPlan? StudyPlan { get; set; }

    public required string Title { get; set; }
    public string? Notes { get; set; }

    public int OrderIndex { get; set; }

    public StudyPlanTopicConfidenceEnum Confidence { get; set; }
    public int? EstimatedMinutes { get; set; }

    public DateOnly? LastStudiedOn { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<StudyPlanTopicAttachment> Attachments { get; set; } = [];
    public ICollection<StudyPlanQuestion> Questions { get; set; } = [];
    public ICollection<StudyPlanEntryTopic> EntryTopics { get; set; } = [];
}
