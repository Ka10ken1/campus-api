namespace CampusApi.Messaging.Contracts;

public record IndexResetMessage
{
    public required string Index { get; init; }
}
