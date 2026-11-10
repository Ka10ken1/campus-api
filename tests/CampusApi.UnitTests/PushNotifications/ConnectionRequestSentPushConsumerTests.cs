using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using CampusApi.Messaging.Events;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.PushNotifications;
using CampusApi.Worker.PushNotifications.Consumers;

namespace CampusApi.UnitTests.PushNotifications;

public class ConnectionRequestSentPushConsumerTests
{
    private readonly CampusDbContext _dbContext = TestDb.Create();
    private readonly RecordingPushNotificationSender _sender = new();
    private readonly Guid _requesterId = Guid.NewGuid();
    private readonly Guid _receiverId = Guid.NewGuid();

    private ConnectionRequestSentPushConsumer Consumer => new(_dbContext, _sender);

    private ConnectionRequestSent Event => new() { RequesterId = _requesterId, ReceiverId = _receiverId };

    [Fact]
    public async Task Tells_the_receiver_who_wants_to_connect()
    {
        _dbContext.Users.Add(new User { Id = _requesterId, DisplayName = "Nino" });
        _dbContext.SaveChanges();

        await Consumer.ConsumeAsync(Event, CancellationToken.None);

        var notification = Assert.Single(_sender.Sent);
        Assert.Equal([_receiverId], notification.UserIds);
        Assert.Equal(PushChannels.Connections, notification.Message.Channel);
        Assert.Equal("New connection request", notification.Message.Title);
        Assert.Equal("Nino wants to connect with you", notification.Message.Body);
    }

    [Fact]
    public async Task Points_the_app_at_the_requester()
    {
        _dbContext.Users.Add(new User { Id = _requesterId, DisplayName = "Nino" });
        _dbContext.SaveChanges();

        await Consumer.ConsumeAsync(Event, CancellationToken.None);

        var data = Assert.Single(_sender.Sent).Message.Data;
        Assert.Equal("connection_request", data["type"]);
        Assert.Equal(_requesterId.ToString(), data["userId"]);
    }

    [Fact]
    public async Task Sends_nothing_when_the_requester_does_not_exist()
    {
        await Consumer.ConsumeAsync(Event, CancellationToken.None);

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task Sends_nothing_when_the_requester_is_deactivated()
    {
        _dbContext.Users.Add(new User { Id = _requesterId, DisplayName = "Nino", IsDeactivated = true });
        _dbContext.SaveChanges();

        await Consumer.ConsumeAsync(Event, CancellationToken.None);

        Assert.Empty(_sender.Sent);
    }
}
