using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Enums.Universities;

namespace CampusApi.Api.Features.Enrollments.Dtos;

public record EnrollmentResponse
{
    public required Guid Id { get; init; }
    public required UniversityResponse University { get; init; }
    public required FieldOfStudyResponse FieldOfStudy { get; init; }
    public required DegreeLevelEnum DegreeLevel { get; init; }
    public required int StartYear { get; init; }
    public int? ExpectedGraduationYear { get; init; }
    public DateTimeOffset? EndedAt { get; init; }
}
