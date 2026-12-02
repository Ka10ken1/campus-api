using System.Net;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums.Connections;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Outbox;

[Collection(ApiCollection.Name)]
public class OutboxTests(ApiFixture api)
{
    private static Task<HttpResponseMessage> SendRequest(TestUser from, TestUser to) =>
        from.Client.PostAsync($"/users/{to.Id}/connection-requests", null);

    private async Task Connect(TestUser first, TestUser second)
    {
        await api.UseDbAsync(async db =>
        {
            db.ConnectionRequests.Add(new ConnectionRequest { Id = Guid.NewGuid(), RequesterUserId = first.Id, ReceiverUserId = second.Id, Status = ConnectionRequestStatusEnum.Accepted });
            await db.SaveChangesAsync();
        });
    }

    private static async Task<Guid> StartConversation(TestUser from, TestUser with)
    {
        var response = await from.Client.PostAsJsonAsync("/conversations", new { userId = with.Id });

        return (await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task A_message_is_saved_and_its_event_is_queued_while_the_broker_is_unreachable()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var conversationId = await StartConversation(ana, bea);

        var response = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "Hello" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var messageId = (await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetGuid();
        var queued = Assert.Single(await api.OutboxMessagesAsync("MessageSentMessage", messageId.ToString()));
        var message = queued.Message();
        Assert.Equal(conversationId, message.GetProperty("conversationId").GetGuid());
        Assert.Equal(ana.Id, message.GetProperty("senderId").GetGuid());
        Assert.Equal([bea.Id], message.GetProperty("recipientIds").EnumerateArray().Select(x => x.GetGuid()));
    }

    [Fact]
    public async Task The_event_does_not_carry_the_text_of_the_message()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var conversationId = await StartConversation(ana, bea);
        var text = $"private-{Guid.NewGuid():N}";

        var response = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = text });

        var messageId = (await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetGuid();
        var queued = Assert.Single(await api.OutboxMessagesAsync("MessageSentMessage", messageId.ToString()));
        Assert.DoesNotContain(text, queued.Body);
    }

    [Fact]
    public async Task A_connection_request_queues_its_event()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();

        await SendRequest(ana, bea);

        var queued = Assert.Single(await api.OutboxMessagesAsync("ConnectionRequestSentMessage", bea.Id.ToString()));
        Assert.Equal(ana.Id, queued.Message().GetProperty("requesterId").GetGuid());
    }

    [Fact]
    public async Task Accepting_a_request_queues_its_event()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await (await SendRequest(ana, bea)).Content.ReadFromJsonAsync<Guid>();

        await bea.Client.PostAsync($"/connection-requests/{requestId}/accept", null);

        var queued = Assert.Single(await api.OutboxMessagesAsync("ConnectionRequestAcceptedMessage", ana.Id.ToString()));
        Assert.Equal(bea.Id, queued.Message().GetProperty("accepterId").GetGuid());
    }

    [Fact]
    public async Task A_rejected_request_queues_no_event()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        await SendRequest(ana, bea);

        var duplicate = await SendRequest(ana, bea);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Single(await api.OutboxMessagesAsync("ConnectionRequestSentMessage", bea.Id.ToString()));
    }

    [Fact]
    public async Task When_two_requests_race_only_the_winners_event_is_queued()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var ana = await api.CreateUserAsync();
            var bea = await api.CreateUserAsync();

            await Task.WhenAll(SendRequest(ana, bea), SendRequest(bea, ana));

            var events = await api.UseDbAsync(db => db.Set<MassTransit.EntityFrameworkCoreIntegration.OutboxMessage>()
                .Where(x => x.MessageType.Contains("ConnectionRequestSentMessage") && x.Body.Contains(ana.Id.ToString()) && x.Body.Contains(bea.Id.ToString()))
                .CountAsync());
            Assert.Equal(1, events);
        }
    }

    [Fact]
    public async Task A_study_session_invitation_queues_its_event()
    {
        var host = await api.CreateUserAsync();
        var friend = await api.CreateUserAsync();
        await Connect(host, friend);
        var conversationId = await StartConversation(host, friend);

        var response = await host.Client.PostAsJsonAsync("/study-sessions", new
        {
            conversationId,
            title = "Algorithms",
            location = "Library",
            startsAt = DateTimeOffset.UtcNow.AddDays(1),
            endsAt = DateTimeOffset.UtcNow.AddDays(1).AddHours(2),
            inviteeIds = new[] { friend.Id }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var queued = Assert.Single(await api.OutboxMessagesAsync("StudySessionInvitedMessage", conversationId.ToString()));
        Assert.Equal(host.Id, queued.Message().GetProperty("inviterId").GetGuid());
        Assert.Equal([friend.Id], queued.Message().GetProperty("inviteeIds").EnumerateArray().Select(x => x.GetGuid()));
    }

    [Fact]
    public async Task A_rejected_study_session_queues_no_event()
    {
        var host = await api.CreateUserAsync();
        var friend = await api.CreateUserAsync();
        await Connect(host, friend);
        var conversationId = await StartConversation(host, friend);

        var response = await host.Client.PostAsJsonAsync("/study-sessions", new
        {
            conversationId,
            title = "Algorithms",
            location = "Library",
            startsAt = DateTimeOffset.UtcNow.AddDays(-1),
            endsAt = DateTimeOffset.UtcNow.AddDays(-1).AddHours(2),
            inviteeIds = new[] { friend.Id }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await api.OutboxMessagesAsync("StudySessionInvitedMessage", conversationId.ToString()));
    }
}
