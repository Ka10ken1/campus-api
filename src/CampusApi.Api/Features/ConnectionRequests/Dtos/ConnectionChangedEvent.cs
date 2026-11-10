namespace CampusApi.Api.Features.ConnectionRequests.Dtos;

public record ConnectionChangedEvent
{
    public required Guid UserId { get; init; }
}
