using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.ReorderStudyPlanQuestions;

public record ReorderStudyPlanQuestionsCommand(Guid PlanId, Guid TopicId, List<Guid>? QuestionIds) : ICommand<Unit>;
