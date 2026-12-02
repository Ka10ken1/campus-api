using CampusApi.Data.Enums.Universities;

namespace CampusApi.Api.Features.Enrollments.Dtos;

public record CreateEnrollmentRequest(
    Guid UniversityEmailId,
    Guid FieldOfStudyId,
    DegreeLevelEnum DegreeLevel,
    int StartYear,
    int? ExpectedGraduationYear);
