namespace CampusApi.Data.Entities.StudyPlans;

public class StudyPlanEntry
{
    public Guid Id { get; set; }

    public Guid StudyPlanId { get; set; }
    public StudyPlan? StudyPlan { get; set; }

    public DateOnly StudiedOn { get; set; }
    public int Minutes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<StudyPlanEntryTopic> Topics { get; set; } = [];
}
