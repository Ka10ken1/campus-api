using CampusApi.Data.Enums.Messaging;


namespace CampusApi.Api.Features.Conversations.Dtos;

public record ConversationResponse
{
    public required Guid Id { get; init; }
    public required ConversationTypeEnum Type { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }
    public string? PhotoUrl { get; init; }
    public required int MemberCount { get; init; }
    public ConversationUserResponse? OtherUser { get; init; }
    public MessageResponse? LastMessage { get; init; }
    public required int UnreadCount { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}
