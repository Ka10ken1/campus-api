using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.Enrollments.Dtos;

namespace CampusApi.Api.Features.Users.Dtos;

// What another student sees; deliberately leaves out email and privacy settings.
public record UserProfileResponse
{
    public required Guid Id { get; init; }
    public required string DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public string? Bio { get; init; }
    public required List<string> Interests { get; init; }
    public required List<string> CanTeach { get; init; }
    public required List<string> WantsToLearn { get; init; }
    public required bool IsStudent { get; init; }
    public EnrollmentResponse? CurrentEnrollment { get; init; }
    public required bool IsBlocked { get; init; }
    public required bool CanMessage { get; init; }
    public ProfileConnectionResponse? Connection { get; init; }
}
