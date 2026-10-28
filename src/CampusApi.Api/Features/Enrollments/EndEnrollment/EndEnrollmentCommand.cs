using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Enrollments.EndEnrollment;

public record EndEnrollmentCommand(Guid EnrollmentId) : ICommand<Unit>;
