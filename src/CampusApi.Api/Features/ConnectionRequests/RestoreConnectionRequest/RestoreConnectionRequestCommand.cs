using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.ConnectionRequests.RestoreConnectionRequest;

public record RestoreConnectionRequestCommand(Guid RequestId) : ICommand<Unit>;
