using CampusApi.Data;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.ServiceTiers;

public class FeatureUsageCleanupJob(CampusDbContext dbContext, TimeProvider timeProvider)
{
    public const string JobId = "cleanup-feature-usages";

    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(35);

    private const int BatchSize = 1000;

    [DisableConcurrentExecution(600)]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow() - KeepFor;

        while (true)
        {
            var old = await dbContext.FeatureUsages
                .Where(x => x.OccurredAt < cutoff)
                .OrderBy(x => x.OccurredAt)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            dbContext.FeatureUsages.RemoveRange(old);

            await dbContext.SaveChangesAsync(cancellationToken);

            dbContext.ChangeTracker.Clear();

            if (old.Count < BatchSize)
            {
                return;
            }
        }
    }
}
