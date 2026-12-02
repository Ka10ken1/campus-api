using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.RestoreStudyPlan;

public record RestoreStudyPlanCommand(Guid PlanId) : ICommand<StudyPlanResponse>;
