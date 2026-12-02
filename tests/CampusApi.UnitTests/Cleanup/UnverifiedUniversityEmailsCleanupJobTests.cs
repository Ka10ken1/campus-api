using CampusApi.Data;
using CampusApi.Data.Entities.Universities;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.Features.UniversityEmails;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.UnitTests.Cleanup;

public class UnverifiedUniversityEmailsCleanupJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 3, 0, 0, TimeSpan.Zero);

    private readonly CampusDbContext _dbContext = TestDb.Create();

    private UnverifiedUniversityEmailsCleanupJob Job => new(_dbContext, new FixedTimeProvider(Now));

    private Guid AddEmail(DateTimeOffset codeExpiresAt, DateTimeOffset? verifiedAt = null, DateTimeOffset? deletedOn = null)
    {
        var id = Guid.NewGuid();

        _dbContext.UniversityEmails.Add(new UniversityEmail
        {
            Id = id,
            UserId = Guid.NewGuid(),
            UniversityId = Guid.NewGuid(),
            Email = $"{id:N}@uni.edu",
            NormalizedEmail = $"{id:N}@uni.edu",
            CodeExpiresAt = codeExpiresAt,
            VerifiedAt = verifiedAt,
            DeletedOn = deletedOn
        });
        _dbContext.SaveChanges();

        return id;
    }

    private List<Guid> RemainingIds() => _dbContext.UniversityEmails.IgnoreQueryFilters().Select(x => x.Id).ToList();

    [Fact]
    public async Task Deletes_unverified_emails_whose_code_expired_over_a_week_ago()
    {
        var stale = AddEmail(Now.AddDays(-8));

        await Job.RunAsync(CancellationToken.None);

        Assert.DoesNotContain(stale, RemainingIds());
    }

    [Fact]
    public async Task Keeps_unverified_emails_with_a_recent_code()
    {
        var recent = AddEmail(Now.AddDays(-6));

        await Job.RunAsync(CancellationToken.None);

        Assert.Contains(recent, RemainingIds());
    }

    [Fact]
    public async Task Keeps_verified_emails()
    {
        var verified = AddEmail(Now.AddDays(-30), verifiedAt: Now.AddDays(-30));

        await Job.RunAsync(CancellationToken.None);

        Assert.Contains(verified, RemainingIds());
    }

    [Fact]
    public async Task Leaves_deleted_emails_alone()
    {
        var deleted = AddEmail(Now.AddDays(-30), deletedOn: Now.AddDays(-20));

        await Job.RunAsync(CancellationToken.None);

        Assert.Contains(deleted, RemainingIds());
    }
}
