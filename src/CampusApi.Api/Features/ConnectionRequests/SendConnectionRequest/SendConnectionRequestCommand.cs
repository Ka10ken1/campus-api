using CampusApi.Api.Common.Cqrs;

namespace CampusApi.Api.Features.ConnectionRequests.SendConnectionRequest;

public record SendConnectionRequestCommand(Guid ReceiverId) : ICommand<Guid>;
