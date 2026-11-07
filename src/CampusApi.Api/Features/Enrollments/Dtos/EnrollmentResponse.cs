using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Enrollments.Dtos;

public record EnrollmentResponse
{
    public required Guid Id { get; init; }
    public required UniversityResponse University { get; init; }
    public required FieldOfStudyResponse FieldOfStudy { get; init; }
    public required DegreeLevel DegreeLevel { get; init; }
    public required int StartYear { get; init; }
    public int? ExpectedGraduationYear { get; init; }
    public DateTimeOffset? EndedAt { get; init; }
}
