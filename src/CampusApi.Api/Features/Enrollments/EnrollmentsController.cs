using CampusApi.Api.Features.Enrollments.CreateEnrollment;
using CampusApi.Api.Features.Enrollments.Dtos;
using CampusApi.Api.Features.Enrollments.EndEnrollment;
using CampusApi.Api.Features.Enrollments.GetEnrollments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.Enrollments;

[Authorize]
[ApiController]
[Route("enrollments")]
public class EnrollmentsController(
    ISender sender
) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<EnrollmentResponse>> CreateEnrollment(CreateEnrollmentRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateEnrollmentCommand(
            request.UniversityEmailId,
            request.FieldOfStudyId,
            request.DegreeLevel,
            request.StartYear,
            request.ExpectedGraduationYear);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpPatch("{id:guid}/end")]
    public async Task<IActionResult> EndEnrollment(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new EndEnrollmentCommand(id), cancellationToken);

        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<List<EnrollmentResponse>>> GetEnrollments(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetEnrollmentsQuery(), cancellationToken);

        return Ok(response);
    }
}
