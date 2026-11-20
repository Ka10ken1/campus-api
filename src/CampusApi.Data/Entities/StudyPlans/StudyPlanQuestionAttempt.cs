using CampusApi.Data.Entities.Files;

namespace CampusApi.Data.Entities.StudyPlans;

public class StudyPlanQuestionAttempt
{
    public Guid Id { get; set; }

    public Guid StudyPlanQuestionId { get; set; }
    public StudyPlanQuestion? StudyPlanQuestion { get; set; }

    public string? ResponseText { get; set; }

    public Guid? ResponseFileId { get; set; }
    public FileObject? ResponseFile { get; set; }

    public string? ResponseUrl { get; set; }

    public bool IsCorrect { get; set; }

    public DateTimeOffset AttemptedAt { get; set; }

    public ICollection<StudyPlanQuestionAttemptAnswer> SelectedAnswers { get; set; } = [];
}
