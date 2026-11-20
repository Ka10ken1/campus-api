using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.StudyPlans.UpdateStudyPlanQuestion;

public record UpdateStudyPlanQuestionCommand(
    Guid PlanId,
    Guid TopicId,
    Guid QuestionId,
    StudyPlanQuestionType Type,
    string? Title,
    string? Explanation,
    List<SaveStudyPlanQuestionAnswerRequest>? Answers) : ICommand<StudyPlanQuestionResponse>;
