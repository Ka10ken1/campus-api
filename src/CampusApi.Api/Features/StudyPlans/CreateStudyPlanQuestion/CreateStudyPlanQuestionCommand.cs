using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanQuestion;

public record CreateStudyPlanQuestionCommand(
    Guid PlanId,
    Guid TopicId,
    StudyPlanQuestionType Type,
    string? Title,
    string? Explanation,
    List<SaveStudyPlanQuestionAnswerRequest>? Answers) : ICommand<StudyPlanQuestionResponse>;
