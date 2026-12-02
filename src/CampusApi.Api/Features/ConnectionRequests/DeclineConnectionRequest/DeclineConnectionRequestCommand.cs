using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.ConnectionRequests.DeclineConnectionRequest;

public record DeclineConnectionRequestCommand(Guid RequestId) : ICommand<Unit>;
