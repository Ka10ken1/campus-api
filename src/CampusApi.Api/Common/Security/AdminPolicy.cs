using System.Security.Claims;
using CampusApi.Data;
using CampusApi.Data.Enums.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CampusApi.Api.Common.Security;

public static class AdminPolicy
{
    public const string Name = "Admin";
}

public class AdminRequirement : IAuthorizationRequirement;

public class AdminAuthorizationHandler(CampusDbContext dbContext) : AuthorizationHandler<AdminRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminRequirement requirement)
    {
        var subject = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(subject, out var userId))
        {
            return;
        }

        var isAdmin = await dbContext.Users.AnyAsync(x => x.Id == userId && x.Role == UserRoleEnum.Admin);

        if (isAdmin)
        {
            context.Succeed(requirement);
        }
    }
}
