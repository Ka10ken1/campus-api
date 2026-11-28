using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Features.Policies.AcceptPolicies;
using CampusApi.Api.Features.Policies.Dtos;
using CampusApi.Api.Features.Policies.GetPolicies;
using CampusApi.Api.Features.Policies.GetPolicy;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Api.Features.Users.GetUserInfo;
using CampusApi.Data.Entities.Policies;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.Policies;

[ApiController]
[Route("policies")]
public class PoliciesController(
    ISender sender
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PolicyResponse>>> GetPolicies(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetPoliciesQuery(), cancellationToken);

        return Ok(response);
    }

    [HttpGet("{slug}")]
    [Produces("text/html")]
    public async Task<IActionResult> GetPolicyPage(string slug, CancellationToken cancellationToken)
    {
        if (!PolicySlugs.TryParse(slug, out var type))
        {
            EntityNotFoundException.Throw(nameof(Policy), slug);
        }

        var policy = await sender.Send(new GetPolicyQuery(type), cancellationToken);

        Response.Headers.ContentSecurityPolicy = PolicyPage.ContentSecurityPolicy;

        return Content(PolicyPage.Render(policy), "text/html; charset=utf-8");
    }

    [Authorize]
    [HttpPost("accept")]
    public async Task<ActionResult<UserInfoResponse>> AcceptPolicies(AcceptPoliciesRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AcceptPoliciesCommand(request.PolicyIds), cancellationToken);

        var userInfo = await sender.Send(new GetUserInfoQuery(), cancellationToken);

        return Ok(userInfo);
    }
}
