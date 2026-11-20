using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanQuestionAttempt;

public record CreateStudyPlanQuestionAttemptCommand(
    Guid PlanId,
    Guid TopicId,
    Guid QuestionId,
    List<Guid>? AnswerIds,
    string? ResponseText,
    Guid? ResponseFileId,
    string? ResponseUrl,
    bool? IsCorrect) : ICommand<StudyPlanQuestionAttemptResponse>;
