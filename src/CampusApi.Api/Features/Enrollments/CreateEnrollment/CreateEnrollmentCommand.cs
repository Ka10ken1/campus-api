using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Enrollments.Dtos;
using CampusApi.Data.Enums.Universities;

namespace CampusApi.Api.Features.Enrollments.CreateEnrollment;

public record CreateEnrollmentCommand(
    Guid UniversityEmailId,
    Guid FieldOfStudyId,
    DegreeLevelEnum DegreeLevel,
    int StartYear,
    int? ExpectedGraduationYear) : ICommand<EnrollmentResponse>;
