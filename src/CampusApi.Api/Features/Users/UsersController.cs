using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Api.Features.Users.GetUserInfo;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.Users;

[Authorize]
[ApiController]
public class UsersController(
    ISender sender
) : ControllerBase
{
    [HttpGet("userInfo")]
    public async Task<ActionResult<UserInfoResponse>> GetUserInfo(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var userInfo = await sender.Send(new GetUserInfoQuery(userId.Value), cancellationToken);

        return Ok(userInfo);
    }
}
