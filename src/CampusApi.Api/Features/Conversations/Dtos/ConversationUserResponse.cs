namespace CampusApi.Api.Features.Conversations.Dtos;

public record ConversationUserResponse
{
    public required Guid Id { get; init; }
    public required string DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public required bool IsDeactivated { get; init; }
}
