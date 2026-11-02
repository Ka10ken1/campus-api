using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.ConnectionRequests.AcceptConnectionRequest;

public record AcceptConnectionRequestCommand(Guid RequestId) : ICommand<Unit>;
