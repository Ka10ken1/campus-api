using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Enrollments.Dtos;

public record CreateEnrollmentRequest(
    Guid UniversityEmailId,
    Guid FieldOfStudyId,
    DegreeLevel DegreeLevel,
    int StartYear,
    int? ExpectedGraduationYear);
