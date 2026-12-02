using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanQuestion;

public record CreateStudyPlanQuestionCommand(
    Guid PlanId,
    Guid TopicId,
    StudyPlanQuestionTypeEnum Type,
    string? Title,
    string? Explanation,
    List<SaveStudyPlanQuestionAnswerRequest>? Answers) : ICommand<StudyPlanQuestionResponse>;
