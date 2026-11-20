using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Users;

namespace CampusApi.Data.Entities.Messaging;

public class Message
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }
    public Conversation? Conversation { get; set; }

    public Guid SenderUserId { get; set; }
    public User? SenderUser { get; set; }

    public required string Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? EditedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public Guid? AttachmentFileId { get; set; }
    public FileObject? AttachmentFile { get; set; }

    public Guid? ReplyToMessageId { get; set; }
    public Message? ReplyToMessage { get; set; }

    public ICollection<MessageReaction> Reactions { get; set; } = [];
}
