using CampusApi.Data;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.UniversityEmails;

public class UnverifiedUniversityEmailsCleanupJob(CampusDbContext dbContext, TimeProvider timeProvider)
{
    public const string JobId = "cleanup-unverified-university-emails";

    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(7);

    private const int BatchSize = 1000;

    [DisableConcurrentExecution(600)]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow() - KeepFor;

        while (true)
        {
            var stale = await dbContext.UniversityEmails
                .Where(x => x.VerifiedAt == null && x.CodeExpiresAt < cutoff)
                .OrderBy(x => x.CodeExpiresAt)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            dbContext.UniversityEmails.RemoveRange(stale);

            await dbContext.SaveChangesAsync(cancellationToken);

            dbContext.ChangeTracker.Clear();

            if (stale.Count < BatchSize)
            {
                return;
            }
        }
    }
}
