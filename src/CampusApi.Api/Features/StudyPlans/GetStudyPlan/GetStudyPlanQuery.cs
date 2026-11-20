using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.GetStudyPlan;

public record GetStudyPlanQuery(Guid PlanId) : IQuery<StudyPlanDetailsResponse>;
