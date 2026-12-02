using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.GetStudyPlans;

public record GetStudyPlansQuery(StudyPlanStatus Status) : IQuery<List<StudyPlanResponse>>;
