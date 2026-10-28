using CampusApi.Api.Features.Enrollments.Dtos;

namespace CampusApi.Api.Features.Users.Dtos;

public record UserInfoResponse
{
    public required Guid Id { get; init; }
    public required string DisplayName { get; init; }
    public string? Email { get; init; }
    public required bool EmailVerified { get; init; }
    public string? AvatarUrl { get; init; }
    public required bool IsStudent { get; init; }
    public EnrollmentResponse? CurrentEnrollment { get; init; }
}
