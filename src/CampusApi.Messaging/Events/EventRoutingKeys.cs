namespace CampusApi.Messaging.Events;

public static class EventRoutingKeys
{
    public const string MessageSent = "message.sent";
    public const string ConnectionRequestSent = "connection.requested";
    public const string ConnectionRequestAccepted = "connection.accepted";
    public const string StudySessionInvited = "session.invited";
}
