using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Enrollments.EndEnrollment;

public record EndEnrollmentCommand(Guid EnrollmentId) : ICommand<Unit>;
