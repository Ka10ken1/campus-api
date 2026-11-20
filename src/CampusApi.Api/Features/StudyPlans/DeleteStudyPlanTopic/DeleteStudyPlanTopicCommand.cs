using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanTopic;

public record DeleteStudyPlanTopicCommand(Guid PlanId, Guid TopicId) : ICommand<Unit>;
