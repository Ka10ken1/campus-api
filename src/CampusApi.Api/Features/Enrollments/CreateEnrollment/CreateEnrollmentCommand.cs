using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Enrollments.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Enrollments.CreateEnrollment;

public record CreateEnrollmentCommand(
    Guid UniversityEmailId,
    Guid FieldOfStudyId,
    DegreeLevel DegreeLevel,
    int StartYear,
    int? ExpectedGraduationYear) : ICommand<EnrollmentResponse>;
