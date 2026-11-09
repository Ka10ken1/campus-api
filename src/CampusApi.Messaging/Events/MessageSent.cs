namespace CampusApi.Messaging.Events;

public record MessageSent : IIntegrationEvent
{
    public static string RoutingKey => EventRoutingKeys.MessageSent;

    public required Guid ConversationId { get; init; }
    public required Guid SenderId { get; init; }
    public required List<Guid> RecipientIds { get; init; }
    public required string Body { get; init; }
}
