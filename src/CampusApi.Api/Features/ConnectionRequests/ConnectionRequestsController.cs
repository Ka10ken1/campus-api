using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Api.Features.ConnectionRequests.AcceptConnectionRequest;
using CampusApi.Api.Features.ConnectionRequests.CancelConnectionRequest;
using CampusApi.Api.Features.ConnectionRequests.DeclineConnectionRequest;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.ConnectionRequests.GetConnectionRequests;
using CampusApi.Api.Features.ConnectionRequests.GetConnections;
using CampusApi.Api.Features.ConnectionRequests.RemoveConnection;
using CampusApi.Api.Features.ConnectionRequests.RestoreConnectionRequest;
using CampusApi.Api.Features.ConnectionRequests.SendConnectionRequest;
using CampusApi.Data.Enums.Connections;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.ConnectionRequests;

[Authorize]
[ApiController]
public class ConnectionRequestsController(
    ISender sender
) : ControllerBase
{
    [HttpGet("connection-requests")]
    public async Task<ActionResult<List<ConnectionRequestResponse>>> GetConnectionRequests(
        [FromQuery] ConnectionRequestDirection direction = ConnectionRequestDirection.Incoming,
        [FromQuery] ConnectionRequestStatusEnum status = ConnectionRequestStatusEnum.Pending,
        CancellationToken cancellationToken = default)
    {
        var response = await sender.Send(new GetConnectionRequestsQuery(direction, status), cancellationToken);

        return Ok(response);
    }

    [HttpGet("connections")]
    public async Task<ActionResult<List<ConnectionResponse>>> GetConnections(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetConnectionsQuery(), cancellationToken);

        return Ok(response);
    }

    [HttpDelete("connections/{userId:guid}")]
    public async Task<IActionResult> RemoveConnection(Guid userId, CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveConnectionCommand(userId), cancellationToken);

        return NoContent();
    }

    [HttpPost("users/{id:guid}/connection-requests")]
    [ServiceTierLimit(FeatureEnum.DailyConnectionRequests)]
    public async Task<ActionResult<Guid>> SendConnectionRequest(Guid id, CancellationToken cancellationToken)
    {
        var requestId = await sender.Send(new SendConnectionRequestCommand(id), cancellationToken);

        return Ok(requestId);
    }

    [HttpPost("connection-requests/{id:guid}/accept")]
    public async Task<IActionResult> AcceptConnectionRequest(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new AcceptConnectionRequestCommand(id), cancellationToken);

        return NoContent();
    }

    [HttpPost("connection-requests/{id:guid}/decline")]
    public async Task<IActionResult> DeclineConnectionRequest(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeclineConnectionRequestCommand(id), cancellationToken);

        return NoContent();
    }

    [HttpPost("connection-requests/{id:guid}/restore")]
    public async Task<IActionResult> RestoreConnectionRequest(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RestoreConnectionRequestCommand(id), cancellationToken);

        return NoContent();
    }

    [HttpDelete("connection-requests/{id:guid}")]
    public async Task<IActionResult> CancelConnectionRequest(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelConnectionRequestCommand(id), cancellationToken);

        return NoContent();
    }
}
