using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.ConnectionRequests.RemoveConnection;

public record RemoveConnectionCommand(Guid UserId) : ICommand<Unit>;
