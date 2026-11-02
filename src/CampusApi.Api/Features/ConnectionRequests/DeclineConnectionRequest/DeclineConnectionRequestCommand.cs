using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.ConnectionRequests.DeclineConnectionRequest;

public record DeclineConnectionRequestCommand(Guid RequestId) : ICommand<Unit>;
