namespace CampusApi.Data.Entities.StudyPlans;

public class StudyPlanQuestionAttemptAnswer
{
    public Guid StudyPlanQuestionAttemptId { get; set; }
    public StudyPlanQuestionAttempt? StudyPlanQuestionAttempt { get; set; }

    public Guid StudyPlanQuestionAnswerId { get; set; }
    public StudyPlanQuestionAnswer? StudyPlanQuestionAnswer { get; set; }
}
