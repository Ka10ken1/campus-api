using CampusApi.Api.Common.Messaging;

namespace CampusApi.Api.Features.ConnectionRequests.SendConnectionRequest;

public record SendConnectionRequestCommand(Guid ReceiverId) : ICommand<Guid>;
