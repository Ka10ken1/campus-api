using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Extensions;

namespace CampusApi.Api.Common.Security;

public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId => httpContextAccessor.HttpContext?.User.GetUserId()
        ?? throw new UnauthorizedException("No authenticated user.");
}
