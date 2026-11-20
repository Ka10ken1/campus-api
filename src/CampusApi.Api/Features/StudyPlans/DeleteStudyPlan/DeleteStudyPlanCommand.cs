using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlan;

public record DeleteStudyPlanCommand(Guid PlanId) : ICommand<Unit>;
