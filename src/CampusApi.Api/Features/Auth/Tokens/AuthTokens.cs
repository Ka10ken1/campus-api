using CampusApi.Data.Entities.Auth;

namespace CampusApi.Api.Features.Auth.Tokens;

public record AuthTokens
{
    public required string AccessToken { get; init; }
    public required string RefreshToken { get; init; }
    public required DateTimeOffset AccessTokenExpiresAt { get; init; }
}
