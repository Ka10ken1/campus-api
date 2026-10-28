using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Features.UniversityEmails.AddUniversityEmail;
using CampusApi.Api.Features.UniversityEmails.Dtos;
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
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var response = await sender.Send(new AddUniversityEmailCommand(userId.Value, request.Email), cancellationToken);

        return Ok(response);
    }
}
