using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.ConnectionRequests.CancelConnectionRequest;

public record CancelConnectionRequestCommand(Guid RequestId) : ICommand<Unit>;
