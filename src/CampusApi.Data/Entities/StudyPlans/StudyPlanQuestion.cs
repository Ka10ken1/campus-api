using CampusApi.Data.Enums.StudyPlans;


namespace CampusApi.Data.Entities.StudyPlans;

public class StudyPlanQuestion
{
    public Guid Id { get; set; }

    public Guid StudyPlanTopicId { get; set; }
    public StudyPlanTopic? StudyPlanTopic { get; set; }

    public StudyPlanQuestionTypeEnum Type { get; set; }

    public required string Title { get; set; }
    public string? Explanation { get; set; }

    public int OrderIndex { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<StudyPlanQuestionAnswer> Answers { get; set; } = [];
    public ICollection<StudyPlanQuestionAttempt> Attempts { get; set; } = [];
}
