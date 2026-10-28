using System.Security.Claims;
using CampusApi.Api.Common.Exceptions;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CampusApi.Api.Common.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new UnauthorizedException("Invalid user identity.");
    }
}
