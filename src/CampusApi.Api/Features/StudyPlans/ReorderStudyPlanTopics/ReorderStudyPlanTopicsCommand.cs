using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.ReorderStudyPlanTopics;

public record ReorderStudyPlanTopicsCommand(Guid PlanId, List<Guid>? TopicIds) : ICommand<Unit>;
