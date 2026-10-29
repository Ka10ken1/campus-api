using CampusApi.Api.Features.BlockedUsers.BlockUser;
using CampusApi.Api.Features.BlockedUsers.Dtos;
using CampusApi.Api.Features.BlockedUsers.GetBlockedUsers;
using CampusApi.Api.Features.BlockedUsers.UnblockUser;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.BlockedUsers;

[Authorize]
[ApiController]
[Route("users")]
public class BlockedUsersController(
    ISender sender
) : ControllerBase
{
    [HttpGet("me/blocked")]
    public async Task<ActionResult<List<BlockedUserResponse>>> GetBlockedUsers(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetBlockedUsersQuery(), cancellationToken);

        return Ok(response);
    }

    [HttpPost("{id:guid}/block")]
    public async Task<IActionResult> BlockUser(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new BlockUserCommand(id), cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}/block")]
    public async Task<IActionResult> UnblockUser(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new UnblockUserCommand(id), cancellationToken);

        return NoContent();
    }
}
