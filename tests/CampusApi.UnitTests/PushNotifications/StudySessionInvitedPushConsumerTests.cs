using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using CampusApi.Messaging.Events;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.PushNotifications;
using CampusApi.Worker.PushNotifications.Consumers;

namespace CampusApi.UnitTests.PushNotifications;

public class StudySessionInvitedPushConsumerTests
{
    private readonly CampusDbContext _dbContext = TestDb.Create();
    private readonly RecordingPushNotificationSender _sender = new();
    private readonly Guid _inviterId = Guid.NewGuid();
    private readonly Guid _sessionId = Guid.NewGuid();
    private readonly Guid _conversationId = Guid.NewGuid();

    private StudySessionInvitedPushConsumer Consumer => new(_dbContext, _sender);

    private StudySessionInvited EventFor(params Guid[] inviteeIds) => new()
    {
        SessionId = _sessionId,
        ConversationId = _conversationId,
        InviterId = _inviterId,
        InviteeIds = [..inviteeIds]
    };

    [Fact]
    public async Task Invites_everyone_on_the_list_with_the_inviter_name()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        _dbContext.Users.Add(new User { Id = _inviterId, DisplayName = "Nino" });
        _dbContext.SaveChanges();

        await Consumer.ConsumeAsync(EventFor(first, second), CancellationToken.None);

        var notification = Assert.Single(_sender.Sent);
        Assert.Equal([first, second], notification.UserIds);
        Assert.Equal(PushChannels.Sessions, notification.Message.Channel);
        Assert.Equal("Study session invite", notification.Message.Title);
        Assert.Equal("Nino invited you to a study session", notification.Message.Body);
    }

    [Fact]
    public async Task Tells_the_app_which_session_and_conversation_to_open()
    {
        _dbContext.Users.Add(new User { Id = _inviterId, DisplayName = "Nino" });
        _dbContext.SaveChanges();

        await Consumer.ConsumeAsync(EventFor(Guid.NewGuid()), CancellationToken.None);

        var data = Assert.Single(_sender.Sent).Message.Data;
        Assert.Equal("study_session", data["type"]);
        Assert.Equal(_sessionId.ToString(), data["sessionId"]);
        Assert.Equal(_conversationId.ToString(), data["conversationId"]);
    }

    [Fact]
    public async Task Sends_nothing_when_the_inviter_does_not_exist()
    {
        await Consumer.ConsumeAsync(EventFor(Guid.NewGuid()), CancellationToken.None);

        Assert.Empty(_sender.Sent);
    }
}
