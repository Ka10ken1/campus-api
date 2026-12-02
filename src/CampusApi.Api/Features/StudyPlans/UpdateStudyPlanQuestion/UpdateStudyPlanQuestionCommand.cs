using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.UpdateStudyPlanQuestion;

public record UpdateStudyPlanQuestionCommand(
    Guid PlanId,
    Guid TopicId,
    Guid QuestionId,
    StudyPlanQuestionTypeEnum Type,
    string? Title,
    string? Explanation,
    List<SaveStudyPlanQuestionAnswerRequest>? Answers) : ICommand<StudyPlanQuestionResponse>;
