using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.CompleteStudyPlan;

public record CompleteStudyPlanCommand(Guid PlanId) : ICommand<StudyPlanResponse>;
