namespace CampusApi.Messaging.Events;

public record StudySessionInvited : IIntegrationEvent
{
    public static string RoutingKey => EventRoutingKeys.StudySessionInvited;

    public required Guid SessionId { get; init; }
    public required Guid ConversationId { get; init; }
    public required Guid InviterId { get; init; }
    public required List<Guid> InviteeIds { get; init; }
}
