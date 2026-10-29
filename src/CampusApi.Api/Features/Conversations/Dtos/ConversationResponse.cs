namespace CampusApi.Api.Features.Conversations.Dtos;

public record ConversationResponse
{
    public required Guid Id { get; init; }
    public required ConversationUserResponse OtherUser { get; init; }
    public MessageResponse? LastMessage { get; init; }
    public required int UnreadCount { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}
