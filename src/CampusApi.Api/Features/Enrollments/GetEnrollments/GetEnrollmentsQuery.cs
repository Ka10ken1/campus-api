using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Enrollments.Dtos;

namespace CampusApi.Api.Features.Enrollments.GetEnrollments;

public record GetEnrollmentsQuery : IQuery<List<EnrollmentResponse>>;
