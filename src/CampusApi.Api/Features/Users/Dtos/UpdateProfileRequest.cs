namespace CampusApi.Api.Features.Users.Dtos;

public record UpdateProfileRequest(
    string DisplayName,
    string? Bio,
    List<string>? Interests,
    List<string>? CanTeach,
    List<string>? WantsToLearn);
