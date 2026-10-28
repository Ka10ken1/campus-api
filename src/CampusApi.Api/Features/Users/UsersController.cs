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
        var userInfo = await sender.Send(new GetUserInfoQuery(), cancellationToken);

        return Ok(userInfo);
    }
}
