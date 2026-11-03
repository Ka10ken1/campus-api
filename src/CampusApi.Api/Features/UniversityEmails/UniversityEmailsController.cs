using CampusApi.Api.Features.UniversityEmails.AddUniversityEmail;
using CampusApi.Api.Features.UniversityEmails.Dtos;
using CampusApi.Api.Features.UniversityEmails.GetUniversityEmails;
using CampusApi.Api.Features.UniversityEmails.VerifyUniversityEmail;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.UniversityEmails;

[Authorize]
[ApiController]
[Route("university-emails")]
public class UniversityEmailsController(
    ISender sender
) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<UniversityEmailResponse>> AddUniversityEmail(AddUniversityEmailRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new AddUniversityEmailCommand(request.Email), cancellationToken);

        return Ok(response);
    }

    [HttpPost("verify")]
    public async Task<ActionResult<UniversityEmailResponse>> VerifyUniversityEmail(VerifyUniversityEmailRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new VerifyUniversityEmailCommand(request.UniversityEmailId, request.Code), cancellationToken);

        return Ok(response);
    }

    [HttpGet]
    public async Task<ActionResult<List<UniversityEmailResponse>>> GetUniversityEmails(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetUniversityEmailsQuery(), cancellationToken);

        return Ok(response);
    }
}
