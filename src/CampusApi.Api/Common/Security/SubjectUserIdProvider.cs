using CampusApi.Api.Common.Extensions;
using Microsoft.AspNetCore.SignalR;

namespace CampusApi.Api.Common.Security;

// Lets SignalR address connections by our user id (the token's sub claim) via Clients.User(id).
public class SubjectUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User.GetUserId().ToString();
}
