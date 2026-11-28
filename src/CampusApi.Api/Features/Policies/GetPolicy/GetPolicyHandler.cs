using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Policies.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Policies;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Policies.GetPolicy;

public class GetPolicyHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider
) : IQueryHandler<GetPolicyQuery, PolicyContentResponse>
{
    public async Task<PolicyContentResponse> Handle(GetPolicyQuery query, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var policy = await dbContext.Policies
            .Where(x => x.Type == query.Type
                && x.PublishedAt <= now
                && !dbContext.Policies.Any(o => o.Type == x.Type && o.Version > x.Version && o.PublishedAt <= now))
            .Select(x => new { x.Type, x.Version, x.PublishedAt, x.Content })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(policy, nameof(Policy), query.Type);

        return new PolicyContentResponse
        {
            Type = policy.Type,
            Title = PolicySlugs.TitleFor(policy.Type),
            Version = policy.Version,
            PublishedAt = policy.PublishedAt,
            Content = policy.Content
        };
    }
}
