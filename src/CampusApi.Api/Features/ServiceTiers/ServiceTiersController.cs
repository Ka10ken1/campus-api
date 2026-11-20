using CampusApi.Api.Features.ServiceTiers.Dtos;
using CampusApi.Api.Features.ServiceTiers.GetCurrentServiceTier;
using CampusApi.Api.Features.ServiceTiers.GetServiceTiers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.ServiceTiers;

[Authorize]
[ApiController]
public class ServiceTiersController(
    ISender sender
) : ControllerBase
{
    [HttpGet("service-tiers")]
    public async Task<ActionResult<List<ServiceTierResponse>>> GetServiceTiers(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetServiceTiersQuery(), cancellationToken);

        return Ok(response);
    }

    [HttpGet("users/info/service-tier")]
    public async Task<ActionResult<CurrentServiceTierResponse>> GetCurrentServiceTier(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetCurrentServiceTierQuery(), cancellationToken);

        return Ok(response);
    }
}
