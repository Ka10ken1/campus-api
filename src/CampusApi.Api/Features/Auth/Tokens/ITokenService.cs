namespace CampusApi.Api.Features.Auth.Tokens;

public interface ITokenService
{
    Task<AuthTokens> CreateTokensAsync(Guid userId, CancellationToken cancellationToken);

    Task<AuthTokens?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);

    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken);
}
