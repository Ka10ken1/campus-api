using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.FieldsOfStudy.GetFieldsOfStudy;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.FieldsOfStudy;

[Authorize]
[ApiController]
[Route("fields-of-study")]
public class FieldsOfStudyController(
    ISender sender
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<FieldOfStudyResponse>>> GetFieldsOfStudy(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetFieldsOfStudyQuery(), cancellationToken);

        return Ok(response);
    }
}
