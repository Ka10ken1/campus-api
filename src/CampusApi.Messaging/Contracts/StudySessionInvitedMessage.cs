namespace CampusApi.Messaging.Contracts;

public record StudySessionInvitedMessage
{
    public required Guid SessionId { get; init; }
    public required Guid ConversationId { get; init; }
    public required Guid InviterId { get; init; }
    public required List<Guid> InviteeIds { get; init; }
}
