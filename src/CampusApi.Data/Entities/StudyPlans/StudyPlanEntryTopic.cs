namespace CampusApi.Data.Entities.StudyPlans;

public class StudyPlanEntryTopic
{
    public Guid StudyPlanEntryId { get; set; }
    public StudyPlanEntry? StudyPlanEntry { get; set; }

    public Guid StudyPlanTopicId { get; set; }
    public StudyPlanTopic? StudyPlanTopic { get; set; }
}
