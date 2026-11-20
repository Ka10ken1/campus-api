using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Paging;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.GetStudyPlanEntries;

public record GetStudyPlanEntriesQuery(Guid PlanId, int Page, int PageSize) : IQuery<PagedResponse<StudyPlanEntryResponse>>;
