using CampusApi.Data;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Messaging;
using CampusApi.Messaging.Contracts;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.PushNotifications;
using CampusApi.Worker.Features.Conversations;

namespace CampusApi.UnitTests.PushNotifications;

public class MessageSentPushConsumerTests
{
    private readonly CampusDbContext _dbContext = TestDb.Create();
    private readonly RecordingPushNotificationSender _sender = new();
    private readonly Guid _senderId = Guid.NewGuid();
    private readonly Guid _recipientId = Guid.NewGuid();
    private readonly Guid _conversationId = Guid.NewGuid();

    private MessageSentPushConsumer Consumer => new(_dbContext, _sender);

    private MessageSentMessage AddMessage(string body, string? groupName = null, params Guid[] recipientIds)
    {
        var messageId = Guid.NewGuid();

        _dbContext.Users.Add(new User { Id = _senderId, DisplayName = "Nino" });
        _dbContext.Conversations.Add(new Conversation
        {
            Id = _conversationId,
            Type = groupName is null ? ConversationTypeEnum.Direct : ConversationTypeEnum.Group,
            Name = groupName
        });
        _dbContext.Messages.Add(new Message { Id = messageId, ConversationId = _conversationId, SenderUserId = _senderId, Body = body });
        _dbContext.SaveChanges();

        return new MessageSentMessage
        {
            MessageId = messageId,
            ConversationId = _conversationId,
            SenderId = _senderId,
            RecipientIds = recipientIds.Length == 0 ? [_recipientId] : [..recipientIds]
        };
    }

    [Fact]
    public async Task Notifies_the_recipient_with_the_sender_name_and_the_message()
    {
        var messageSent = AddMessage("See you at the library");

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        var notification = Assert.Single(_sender.Sent);
        Assert.Equal([_recipientId], notification.UserIds);
        Assert.Equal(PushChannels.Messages, notification.Message.Channel);
        Assert.Equal("Nino", notification.Message.Title);
        Assert.Equal("See you at the library", notification.Message.Body);
    }

    [Fact]
    public async Task Tells_the_app_which_conversation_to_open()
    {
        var messageSent = AddMessage("Hi");

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        var data = Assert.Single(_sender.Sent).Message.Data;
        Assert.Equal("message", data["type"]);
        Assert.Equal(_conversationId.ToString(), data["conversationId"]);
    }

    [Fact]
    public async Task Cuts_a_long_message_down_to_a_preview()
    {
        var messageSent = AddMessage(new string('a', 300));

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        var body = Assert.Single(_sender.Sent).Message.Body;
        Assert.Equal(121, body.Length);
        Assert.EndsWith("…", body);
    }

    [Fact]
    public async Task Does_not_cut_a_message_at_the_preview_limit()
    {
        var messageSent = AddMessage(new string('a', 120));

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        Assert.Equal(new string('a', 120), Assert.Single(_sender.Sent).Message.Body);
    }

    [Fact]
    public async Task Uses_the_group_name_as_title_and_prefixes_the_sender_in_a_group()
    {
        var messageSent = AddMessage("Anyone free tonight?", groupName: "Study group");

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        var message = Assert.Single(_sender.Sent).Message;
        Assert.Equal("Study group", message.Title);
        Assert.Equal("Nino: Anyone free tonight?", message.Body);
    }

    [Fact]
    public async Task Skips_recipients_who_blocked_the_sender()
    {
        var blocker = Guid.NewGuid();
        var friend = Guid.NewGuid();
        var messageSent = AddMessage("Hi all", "Group", blocker, friend);
        _dbContext.BlockedUsers.Add(new BlockedUser { UserId = blocker, BlockedUserId = _senderId });
        _dbContext.SaveChanges();

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        Assert.Equal([friend], Assert.Single(_sender.Sent).UserIds);
    }

    [Fact]
    public async Task Still_notifies_recipients_the_sender_blocked()
    {
        var messageSent = AddMessage("Hi");
        _dbContext.BlockedUsers.Add(new BlockedUser { UserId = _senderId, BlockedUserId = _recipientId });
        _dbContext.SaveChanges();

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        Assert.Equal([_recipientId], Assert.Single(_sender.Sent).UserIds);
    }

    [Fact]
    public async Task Sends_nothing_when_every_recipient_blocked_the_sender()
    {
        var messageSent = AddMessage("Hi");
        _dbContext.BlockedUsers.Add(new BlockedUser { UserId = _recipientId, BlockedUserId = _senderId });
        _dbContext.SaveChanges();

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task Sends_nothing_when_the_message_no_longer_exists()
    {
        var messageSent = AddMessage("Hi") with { MessageId = Guid.NewGuid() };

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task Sends_nothing_when_the_sender_does_not_exist()
    {
        var messageSent = AddMessage("Hi") with { SenderId = Guid.NewGuid() };

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        Assert.Empty(_sender.Sent);
    }

    private MessageSentMessage AddAttachment(MessageSentMessage messageSent, string contentType)
    {
        var file = new FileObject
        {
            Id = Guid.NewGuid(),
            CreatedByUserId = _senderId,
            BucketId = Guid.NewGuid(),
            MediaStoreId = Guid.NewGuid(),
            StorageKey = "store/file",
            ContentType = contentType
        };

        _dbContext.FileObjects.Add(file);
        _dbContext.Messages.Find(messageSent.MessageId)!.AttachmentFileId = file.Id;
        _dbContext.SaveChanges();

        return messageSent;
    }

    [Theory]
    [InlineData("image/jpeg", "", "Photo")]
    [InlineData("application/pdf", "", "Document")]
    [InlineData("image/png", "Board from today", "Photo: Board from today")]
    public async Task Describes_attachments_in_the_preview(string contentType, string caption, string preview)
    {
        var messageSent = AddAttachment(AddMessage(caption), contentType);

        await Consumer.Consume(TestConsumeContext.For(messageSent));

        Assert.Equal(preview, Assert.Single(_sender.Sent).Message.Body);
    }
}
