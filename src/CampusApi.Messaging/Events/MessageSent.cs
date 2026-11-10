namespace CampusApi.Messaging.Events;

public record MessageSent
{
    public required Guid MessageId { get; init; }
    public required Guid ConversationId { get; init; }
    public required Guid SenderId { get; init; }
    public required List<Guid> RecipientIds { get; init; }
}
