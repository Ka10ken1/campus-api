using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.ReorderStudyPlanTopics;

public record ReorderStudyPlanTopicsCommand(Guid PlanId, List<Guid>? TopicIds) : ICommand<Unit>;
