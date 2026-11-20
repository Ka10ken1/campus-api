using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanQuestion;

public record DeleteStudyPlanQuestionCommand(Guid PlanId, Guid TopicId, Guid QuestionId) : ICommand<Unit>;
