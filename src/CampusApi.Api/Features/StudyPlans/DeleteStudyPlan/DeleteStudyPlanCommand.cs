using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlan;

public record DeleteStudyPlanCommand(Guid PlanId) : ICommand<Unit>;
