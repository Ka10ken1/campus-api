using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanQuestion;

public record DeleteStudyPlanQuestionCommand(Guid PlanId, Guid TopicId, Guid QuestionId) : ICommand<Unit>;
