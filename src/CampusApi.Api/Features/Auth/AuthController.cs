using CampusApi.Api.Common.RateLimiting;
using CampusApi.Api.Features.Auth.Dtos;
using CampusApi.Api.Features.Auth.ExternalLogin;
using CampusApi.Api.Features.Auth.Logout;
using CampusApi.Api.Features.Auth.Refresh;
using CampusApi.Api.Features.Auth.Tokens;
using CampusApi.Data.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CampusApi.Api.Features.Auth;

[ApiController]
[EnableRateLimiting(nameof(RateLimitPolicy.Auth))]
[Route("auth")]
public class AuthController(ISender sender) : ControllerBase
{
    [HttpPost("external")]
    public async Task<ActionResult<AuthTokens>> ExternalLogin(ExternalLoginRequest request, CancellationToken cancellationToken)
    {
        var tokens = await sender.Send(new ExternalLoginCommand(request.Provider, request.IdToken), cancellationToken);

        return Ok(tokens);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthTokens>> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var tokens = await sender.Send(new RefreshCommand(request.RefreshToken), cancellationToken);

        return Ok(tokens);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new LogoutCommand(request.RefreshToken), cancellationToken);

        return NoContent();
    }
}
