using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Api.Features.Universities.GetUniversities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.Universities;

[Authorize]
[ApiController]
[Route("universities")]
public class UniversitiesController(
    ISender sender
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<UniversityDetailsResponse>>> GetUniversities(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetUniversitiesQuery(), cancellationToken);

        return Ok(response);
    }
}
