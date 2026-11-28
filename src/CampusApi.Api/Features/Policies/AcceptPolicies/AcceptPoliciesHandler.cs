using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Policies;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Policies.AcceptPolicies;

public class AcceptPoliciesHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<AcceptPoliciesCommand, Unit>
{
    public async Task<Unit> Handle(AcceptPoliciesCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();
        var policyIds = (command.PolicyIds ?? []).Distinct().ToList();

        if (policyIds.Count == 0)
        {
            throw new BadRequestException("Choose at least one policy to accept.");
        }

        var currentCount = await dbContext.Policies
            .CountAsync(x => policyIds.Contains(x.Id)
                && x.PublishedAt <= now
                && !dbContext.Policies.Any(o => o.Type == x.Type && o.Version > x.Version && o.PublishedAt <= now), cancellationToken);

        if (currentCount != policyIds.Count)
        {
            throw new ConflictException("A newer version of these policies is available. Review it and accept again.");
        }

        var alreadyAccepted = await dbContext.AcceptedPolicies
            .Where(x => x.UserId == userId && policyIds.Contains(x.PolicyId))
            .Select(x => x.PolicyId)
            .ToListAsync(cancellationToken);

        dbContext.AcceptedPolicies.AddRange(policyIds.Except(alreadyAccepted).Select(x => new AcceptedPolicy
        {
            UserId = userId,
            PolicyId = x,
            AcceptedAt = now
        }));

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
        }

        return Unit.Value;
    }
}
