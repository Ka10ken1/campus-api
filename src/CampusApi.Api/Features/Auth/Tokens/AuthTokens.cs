namespace CampusApi.Api.Features.Auth.Tokens;

public record AuthTokens(string AccessToken, string RefreshToken, DateTimeOffset AccessTokenExpiresAt);
