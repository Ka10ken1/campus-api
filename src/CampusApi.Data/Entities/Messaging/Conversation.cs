using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Messaging;

namespace CampusApi.Data.Entities.Messaging;

public class Conversation
{
    public Guid Id { get; set; }

    public ConversationTypeEnum Type { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }

    public Guid MediaStoreId { get; set; }

    public Guid? PhotoFileId { get; set; }
    public FileObject? PhotoFile { get; set; }
    public string? PhotoUrl { get; set; }

    public string? DirectKey { get; set; }

    public Guid? CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastMessageAt { get; set; }

    public ICollection<ConversationParticipant> Participants { get; set; } = [];
    public ICollection<Message> Messages { get; set; } = [];
}
