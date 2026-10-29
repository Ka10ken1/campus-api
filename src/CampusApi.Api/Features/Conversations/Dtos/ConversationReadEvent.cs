namespace CampusApi.Api.Features.Conversations.Dtos;

public record ConversationReadEvent
{
    public required Guid ConversationId { get; init; }
    public required Guid UserId { get; init; }
    public required DateTimeOffset ReadAt { get; init; }
}
