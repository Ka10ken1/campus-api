using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Paging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.Api.Features.StudyPlans.GetStudyPlanEntries;

public class GetStudyPlanEntriesHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetStudyPlanEntriesQuery, PagedResponse<StudyPlanEntryResponse>>
{
    public async Task<PagedResponse<StudyPlanEntryResponse>> Handle(GetStudyPlanEntriesQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, StudyPlanLimits.MaxEntriesPageSize);

        var planExists = await dbContext.StudyPlans.AnyAsync(x => x.Id == query.PlanId && x.OwnerUserId == userId, cancellationToken);

        if (!planExists)
        {
            EntityNotFoundException.Throw(nameof(StudyPlan), query.PlanId);
        }

        var items = await dbContext.StudyPlanEntries
            .Where(x => x.StudyPlanId == query.PlanId)
            .OrderByDescending(x => x.StudiedOn)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .Select(x => new StudyPlanEntryResponse
            {
                Id = x.Id,
                StudiedOn = x.StudiedOn,
                Minutes = x.Minutes,
                TopicIds = x.Topics.Select(t => t.StudyPlanTopicId).ToList(),
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResponse<StudyPlanEntryResponse>
        {
            Items = items.Take(pageSize).ToList(),
            Page = page,
            PageSize = pageSize,
            HasMore = items.Count > pageSize
        };
    }
}
