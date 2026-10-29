using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CampusApi.Api.Features.Conversations.Realtime;

// Push-only: clients listen here and send through the REST endpoints, so validation lives in one place.
[Authorize]
public class ChatHub : Hub<IChatClient>;
