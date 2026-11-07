using CampusApi.Data.Entities.Users;

namespace CampusApi.Data.Entities.Messaging;

public class Message
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }
    public Conversation? Conversation { get; set; }

    public Guid SenderId { get; set; }
    public User? Sender { get; set; }

    public required string Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
