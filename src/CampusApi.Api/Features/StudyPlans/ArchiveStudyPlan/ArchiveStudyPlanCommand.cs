using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.ArchiveStudyPlan;

public record ArchiveStudyPlanCommand(Guid PlanId) : ICommand<StudyPlanResponse>;
