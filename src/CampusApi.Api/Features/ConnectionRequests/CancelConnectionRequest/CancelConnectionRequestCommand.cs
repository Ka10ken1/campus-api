using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.ConnectionRequests.CancelConnectionRequest;

public record CancelConnectionRequestCommand(Guid RequestId) : ICommand<Unit>;
