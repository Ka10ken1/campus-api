using CampusApi.Data.Entities.Files;

namespace CampusApi.Data.Entities.StudyPlans;

public class StudyPlanTopicAttachment
{
    public Guid Id { get; set; }

    public Guid StudyPlanTopicId { get; set; }
    public StudyPlanTopic? StudyPlanTopic { get; set; }

    public Guid FileId { get; set; }
    public FileObject? File { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
