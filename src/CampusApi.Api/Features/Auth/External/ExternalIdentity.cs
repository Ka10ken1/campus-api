namespace CampusApi.Api.Features.Auth.External;

public record ExternalIdentity(string Subject, string? Email, bool EmailVerified, string? Name, string? PictureUrl);
