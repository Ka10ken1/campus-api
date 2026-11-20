using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.GetStudyPlans;

public record GetStudyPlansQuery(StudyPlanStatus Status) : IQuery<List<StudyPlanResponse>>;
