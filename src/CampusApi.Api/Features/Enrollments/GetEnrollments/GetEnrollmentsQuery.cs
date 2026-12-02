using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Enrollments.Dtos;

namespace CampusApi.Api.Features.Enrollments.GetEnrollments;

public record GetEnrollmentsQuery : IQuery<List<EnrollmentResponse>>;
