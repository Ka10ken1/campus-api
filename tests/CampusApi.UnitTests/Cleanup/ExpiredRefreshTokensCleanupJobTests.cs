using CampusApi.Data;
using CampusApi.Data.Entities.Auth;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.Features.Auth;

namespace CampusApi.UnitTests.Cleanup;

public class ExpiredRefreshTokensCleanupJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 3, 0, 0, TimeSpan.Zero);

    private readonly CampusDbContext _dbContext = TestDb.Create();

    private ExpiredRefreshTokensCleanupJob Job => new(_dbContext, new FixedTimeProvider(Now));

    private Guid AddToken(DateTimeOffset expiresAt, DateTimeOffset? revokedAt = null)
    {
        var id = Guid.NewGuid();

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = id,
            UserId = Guid.NewGuid(),
            TokenHash = id.ToString("N"),
            SessionId = Guid.NewGuid(),
            CreatedAt = expiresAt.AddDays(-30),
            ExpiresAt = expiresAt,
            RevokedAt = revokedAt
        });
        _dbContext.SaveChanges();

        return id;
    }

    [Fact]
    public async Task Deletes_expired_tokens_and_keeps_the_rest()
    {
        var expired = AddToken(Now.AddMinutes(-1));
        var expiredRevoked = AddToken(Now.AddDays(-3), revokedAt: Now.AddDays(-10));
        var valid = AddToken(Now.AddDays(5));
        var revokedButNotExpired = AddToken(Now.AddDays(5), revokedAt: Now.AddDays(-1));

        await Job.RunAsync(CancellationToken.None);

        var remaining = _dbContext.RefreshTokens.Select(x => x.Id).ToHashSet();
        Assert.Equal(new[] { valid, revokedButNotExpired }.Order(), remaining.Order());
        Assert.DoesNotContain(expired, remaining);
        Assert.DoesNotContain(expiredRevoked, remaining);
    }

    [Fact]
    public async Task Deletes_more_than_one_batch()
    {
        for (var i = 0; i < 2500; i++)
        {
            _dbContext.RefreshTokens.Add(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                TokenHash = Guid.NewGuid().ToString("N"),
                SessionId = Guid.NewGuid(),
                ExpiresAt = Now.AddDays(-1)
            });
        }
        _dbContext.SaveChanges();

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_dbContext.RefreshTokens);
    }
}
