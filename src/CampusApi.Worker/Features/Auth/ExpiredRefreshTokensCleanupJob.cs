using CampusApi.Data;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.Auth;

public class ExpiredRefreshTokensCleanupJob(CampusDbContext dbContext, TimeProvider timeProvider)
{
    public const string JobId = "cleanup-expired-refresh-tokens";

    private const int BatchSize = 1000;

    [DisableConcurrentExecution(600)]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        while (true)
        {
            var expired = await dbContext.RefreshTokens
                .Where(x => x.ExpiresAt < now)
                .OrderBy(x => x.ExpiresAt)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            dbContext.RefreshTokens.RemoveRange(expired);

            await dbContext.SaveChangesAsync(cancellationToken);

            dbContext.ChangeTracker.Clear();

            if (expired.Count < BatchSize)
            {
                return;
            }
        }
    }
}
