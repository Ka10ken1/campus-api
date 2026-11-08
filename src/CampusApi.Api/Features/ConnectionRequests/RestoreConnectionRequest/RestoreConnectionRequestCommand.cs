using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.ConnectionRequests.RestoreConnectionRequest;

public record RestoreConnectionRequestCommand(Guid RequestId) : ICommand<Unit>;
