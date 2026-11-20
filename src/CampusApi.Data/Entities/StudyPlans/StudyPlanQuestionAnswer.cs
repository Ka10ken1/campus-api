using CampusApi.Data.Entities.Files;

namespace CampusApi.Data.Entities.StudyPlans;

public class StudyPlanQuestionAnswer
{
    public Guid Id { get; set; }

    public Guid StudyPlanQuestionId { get; set; }
    public StudyPlanQuestion? StudyPlanQuestion { get; set; }

    public string? Text { get; set; }

    public Guid? FileId { get; set; }
    public FileObject? File { get; set; }

    public string? Url { get; set; }

    public bool IsCorrect { get; set; }

    public int OrderIndex { get; set; }
}
