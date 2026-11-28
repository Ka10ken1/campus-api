using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Policies.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Policies.GetPolicies;

public class GetPoliciesHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider
) : IQueryHandler<GetPoliciesQuery, List<PolicyResponse>>
{
    public async Task<List<PolicyResponse>> Handle(GetPoliciesQuery query, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var policies = await dbContext.Policies
            .Where(x => x.PublishedAt <= now
                && !dbContext.Policies.Any(o => o.Type == x.Type && o.Version > x.Version && o.PublishedAt <= now))
            .OrderBy(x => x.Type)
            .Select(x => new { x.Id, x.Type, x.Version, x.PublishedAt })
            .ToListAsync(cancellationToken);

        return policies
            .Select(x => new PolicyResponse
            {
                Id = x.Id,
                Type = x.Type,
                Title = PolicySlugs.TitleFor(x.Type),
                Slug = PolicySlugs.For(x.Type),
                Version = x.Version,
                PublishedAt = x.PublishedAt
            })
            .ToList();
    }
}
