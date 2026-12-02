using CampusApi.Data;
using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.Features.ServiceTiers;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.UnitTests.Cleanup;

public class FeatureUsageCleanupJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 3, 30, 0, TimeSpan.Zero);

    private readonly CampusDbContext _dbContext = TestDb.Create();

    private FeatureUsageCleanupJob Job => new(_dbContext, new FixedTimeProvider(Now));

    private Guid AddUsage(DateTimeOffset occurredAt)
    {
        var id = Guid.NewGuid();

        _dbContext.FeatureUsages.Add(new FeatureUsage
        {
            Id = id,
            UserId = Guid.NewGuid(),
            FeatureId = FeatureEnum.DailyConnectionRequests,
            OccurredAt = occurredAt
        });
        _dbContext.SaveChanges();

        return id;
    }

    [Fact]
    public async Task Deletes_usages_older_than_35_days_and_keeps_the_rest()
    {
        var old = AddUsage(Now.AddDays(-36));
        var justOld = AddUsage(Now - FeatureUsageCleanupJob.KeepFor - TimeSpan.FromSeconds(1));
        var recent = AddUsage(Now.AddDays(-34));
        var today = AddUsage(Now.AddHours(-1));

        await Job.RunAsync(CancellationToken.None);

        var remaining = _dbContext.FeatureUsages.Select(x => x.Id).ToHashSet();
        Assert.Equal(new[] { recent, today }.Order(), remaining.Order());
        Assert.DoesNotContain(old, remaining);
        Assert.DoesNotContain(justOld, remaining);
    }

    [Fact]
    public async Task Deletes_more_than_one_batch()
    {
        for (var i = 0; i < 1001; i++)
        {
            _dbContext.FeatureUsages.Add(new FeatureUsage
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                FeatureId = FeatureEnum.MonthlyAiHelperRequests,
                OccurredAt = Now.AddDays(-40).AddMinutes(i)
            });
        }
        _dbContext.SaveChanges();

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_dbContext.FeatureUsages);
    }
}
