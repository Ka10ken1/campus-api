using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Messaging;

namespace CampusApi.Data.Entities.Messaging;

public class ConversationParticipant
{
    public Guid ConversationId { get; set; }
    public Conversation? Conversation { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public ParticipantRoleEnum Role { get; set; }

    public DateTimeOffset JoinedAt { get; set; }
    public DateTimeOffset? LastReadAt { get; set; }
}
