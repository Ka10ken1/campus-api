using System.Text.Json.Serialization;
using CampusApi.Data.Enums.Messaging;

namespace CampusApi.Api.Features.Conversations.Dtos;

public record MessageResponse
{
    public required Guid Id { get; init; }
    public required Guid ConversationId { get; init; }
    public required Guid SenderId { get; init; }
    public required string Body { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? EditedAt { get; init; }
    public bool IsDeleted { get; init; }
    public MessageAttachmentResponse? Attachment { get; init; }
    public MessageReplyResponse? ReplyTo { get; init; }
    public List<MessageReactionResponse> Reactions { get; init; } = [];
}

public record MessageReplyResponse
{
    public required Guid Id { get; init; }
    public required Guid SenderId { get; init; }
    public required string Body { get; init; }
    public required bool IsDeleted { get; init; }
    public string? AttachmentContentType { get; init; }
}

public record MessageAttachmentResponse
{
    public required Guid FileId { get; init; }
    public required string ContentType { get; init; }
    public string? FileName { get; init; }
    public required long SizeBytes { get; init; }

    // A short-lived signed link; only filled in where the app needs to show the file.
    public string? Url { get; init; }

    [JsonIgnore]
    public string StorageKey { get; init; } = string.Empty;
}

public record MessageReactionResponse
{
    public required MessageReactionTypeEnum Reaction { get; init; }
    public required Guid UserId { get; init; }
}
