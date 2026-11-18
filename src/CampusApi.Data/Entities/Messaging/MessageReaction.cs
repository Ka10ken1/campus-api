using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;

namespace CampusApi.Data.Entities.Messaging;

public class MessageReaction
{
    public Guid MessageId { get; set; }
    public Message? Message { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public MessageReactionType ReactionId { get; set; }
    public Reaction? Reaction { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
