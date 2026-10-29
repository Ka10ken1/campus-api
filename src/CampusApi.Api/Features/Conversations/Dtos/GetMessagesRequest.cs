namespace CampusApi.Api.Features.Conversations.Dtos;

public record GetMessagesRequest
{
    // Id of the oldest message already loaded; omit for the newest messages.
    public Guid? Before { get; init; }
    public int Limit { get; init; } = 50;
}
