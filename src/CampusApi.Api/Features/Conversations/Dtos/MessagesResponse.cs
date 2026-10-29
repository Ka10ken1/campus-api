namespace CampusApi.Api.Features.Conversations.Dtos;

public record MessagesResponse
{
    // Newest first.
    public required List<MessageResponse> Items { get; init; }
    public required bool HasMore { get; init; }
}
