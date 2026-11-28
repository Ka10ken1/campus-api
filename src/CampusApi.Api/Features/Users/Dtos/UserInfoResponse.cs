using CampusApi.Api.Features.Enrollments.Dtos;
using CampusApi.Api.Features.Policies.Dtos;

namespace CampusApi.Api.Features.Users.Dtos;

public record UserInfoResponse
{
    public required Guid Id { get; init; }
    public required string DisplayName { get; init; }
    public string? Email { get; init; }
    public required bool EmailVerified { get; init; }
    public string? AvatarUrl { get; init; }
    public string? Bio { get; init; }
    public required List<string> Interests { get; init; }
    public required List<string> CanTeach { get; init; }
    public required List<string> WantsToLearn { get; init; }
    public required PrivacySettingsResponse Privacy { get; init; }
    public required bool IsStudent { get; init; }
    public EnrollmentResponse? CurrentEnrollment { get; init; }
    public List<PolicyResponse> PendingPolicies { get; init; } = [];
}
