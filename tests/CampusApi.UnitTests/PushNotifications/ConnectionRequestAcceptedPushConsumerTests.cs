using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using CampusApi.Messaging.Events;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.PushNotifications;
using CampusApi.Worker.PushNotifications.Consumers;

namespace CampusApi.UnitTests.PushNotifications;

public class ConnectionRequestAcceptedPushConsumerTests
{
    private readonly CampusDbContext _dbContext = TestDb.Create();
    private readonly RecordingPushNotificationSender _sender = new();
    private readonly Guid _requesterId = Guid.NewGuid();
    private readonly Guid _accepterId = Guid.NewGuid();

    private ConnectionRequestAcceptedPushConsumer Consumer => new(_dbContext, _sender);

    private ConnectionRequestAccepted Event => new() { RequesterId = _requesterId, AccepterId = _accepterId };

    [Fact]
    public async Task Tells_the_requester_who_accepted()
    {
        _dbContext.Users.Add(new User { Id = _accepterId, DisplayName = "Bea" });
        _dbContext.SaveChanges();

        await Consumer.ConsumeAsync(Event, CancellationToken.None);

        var notification = Assert.Single(_sender.Sent);
        Assert.Equal([_requesterId], notification.UserIds);
        Assert.Equal(PushChannels.Connections, notification.Message.Channel);
        Assert.Equal("Connection accepted", notification.Message.Title);
        Assert.Equal("Bea accepted your connection request", notification.Message.Body);
    }

    [Fact]
    public async Task Points_the_app_at_the_person_who_accepted()
    {
        _dbContext.Users.Add(new User { Id = _accepterId, DisplayName = "Bea" });
        _dbContext.SaveChanges();

        await Consumer.ConsumeAsync(Event, CancellationToken.None);

        var data = Assert.Single(_sender.Sent).Message.Data;
        Assert.Equal("connection_accepted", data["type"]);
        Assert.Equal(_accepterId.ToString(), data["userId"]);
    }

    [Fact]
    public async Task Sends_nothing_when_the_accepter_does_not_exist()
    {
        await Consumer.ConsumeAsync(Event, CancellationToken.None);

        Assert.Empty(_sender.Sent);
    }
}
