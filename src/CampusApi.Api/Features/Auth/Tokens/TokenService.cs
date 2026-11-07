using CampusApi.Data;
using CampusApi.Data.Entities.Auth;
using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CampusApi.Api.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CampusApi.Api.Features.Auth.Tokens;

public class TokenService(
    CampusDbContext dbContext,
    IOptions<JwtOptions> options,
    TimeProvider timeProvider
) : ITokenService
{
    private readonly JwtOptions jwt = options.Value;

    public async Task<AuthTokens> CreateTokensAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var (_, rawRefreshToken) = AddRefreshToken(userId, Guid.NewGuid(), now);

        await dbContext.SaveChangesAsync(cancellationToken);

        return BuildTokens(userId, rawRefreshToken, now);
    }

    public async Task<AuthTokens> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var token = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(x => x.TokenHash == Hash(refreshToken), cancellationToken);

        if (token is null)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        // A revoked token being presented again means it was stolen or replayed.
        if (token.RevokedAt is not null)
        {
            await RevokeSessionAsync(token.SessionId, now, cancellationToken);

            throw new UnauthorizedException("Invalid refresh token.");
        }

        if (token.ExpiresAt <= now)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        var userIsActive = await dbContext.Users.AnyAsync(x => x.Id == token.UserId, cancellationToken);

        if (!userIsActive)
        {
            await RevokeSessionAsync(token.SessionId, now, cancellationToken);

            throw new UnauthorizedException("Invalid refresh token.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var (nextToken, rawRefreshToken) = AddRefreshToken(token.UserId, token.SessionId, now);

        // Only one concurrent request can flip RevokedAt from null; the others are replays.
        var claimed = await dbContext.RefreshTokens
            .Where(x => x.Id == token.Id && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x
                .SetProperty(t => t.RevokedAt, now)
                .SetProperty(t => t.ReplacedByTokenId, nextToken.Id), cancellationToken);

        if (claimed == 0)
        {
            await transaction.RollbackAsync(cancellationToken);

            await RevokeSessionAsync(token.SessionId, now, cancellationToken);

            throw new UnauthorizedException("Invalid refresh token.");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return BuildTokens(token.UserId, rawRefreshToken, now);
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var token = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(x => x.TokenHash == Hash(refreshToken), cancellationToken);

        if (token is not null)
        {
            await RevokeSessionAsync(token.SessionId, timeProvider.GetUtcNow(), cancellationToken);
        }
    }

    private Task RevokeSessionAsync(Guid sessionId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        return dbContext.RefreshTokens
            .Where(x => x.SessionId == sessionId && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(t => t.RevokedAt, now), cancellationToken);
    }

    private (RefreshToken Token, string RawToken) AddRefreshToken(Guid userId, Guid sessionId, DateTimeOffset now)
    {
        var rawToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));

        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SessionId = sessionId,
            TokenHash = Hash(rawToken),
            CreatedAt = now,
            ExpiresAt = now.AddDays(jwt.RefreshTokenDays)
        };

        dbContext.RefreshTokens.Add(token);

        return (token, rawToken);
    }

    private AuthTokens BuildTokens(Guid userId, string rawRefreshToken, DateTimeOffset now)
    {
        var expiresAt = now.AddMinutes(jwt.AccessTokenMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())]),
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)), SecurityAlgorithms.HmacSha256)
        };

        var accessToken = new JsonWebTokenHandler().CreateToken(descriptor);

        return new AuthTokens
        {
            AccessToken = accessToken,
            RefreshToken = rawRefreshToken,
            AccessTokenExpiresAt = expiresAt
        };
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
