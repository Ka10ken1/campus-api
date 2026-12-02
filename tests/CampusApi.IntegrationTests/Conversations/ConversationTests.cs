using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.Connections;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Conversations;

[Collection(ApiCollection.Name)]
public class ConversationTests(ApiFixture api)
{
    private static async Task<Guid> Start(TestUser from, TestUser with)
    {
        var response = await from.Client.PostAsJsonAsync("/conversations", new { userId = with.Id });

        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Starting_a_conversation_returns_a_direct_chat_with_the_other_person()
    {
        var ana = await api.CreateUserAsync("Ana");
        var bea = await api.CreateUserAsync("Bea");

        var response = await ana.Client.PostAsJsonAsync("/conversations", new { userId = bea.Id });

        var conversation = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Direct", conversation.GetProperty("type").GetString());
        Assert.Equal(bea.Id, conversation.GetProperty("otherUser").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Starting_the_same_conversation_again_returns_the_existing_one()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();

        var first = await Start(ana, bea);
        var second = await Start(ana, bea);
        var fromTheOtherSide = await Start(bea, ana);

        Assert.Equal(first, second);
        Assert.Equal(first, fromTheOtherSide);
    }

    [Fact]
    public async Task Many_conversations_started_at_the_same_moment_end_up_as_one()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var ana = await api.CreateUserAsync();
            var bea = await api.CreateUserAsync();

            var ids = await Task.WhenAll(Enumerable.Range(0, 10).Select(i => i % 2 == 0 ? Start(ana, bea) : Start(bea, ana)));

            Assert.Single(ids.Distinct());
            var count = await api.UseDbAsync(db => db.Conversations
                .CountAsync(x => x.Participants.Any(p => p.UserId == ana.Id) && x.Participants.Any(p => p.UserId == bea.Id)));
            Assert.Equal(1, count);
        }
    }

    [Fact]
    public async Task You_cannot_start_a_conversation_with_yourself()
    {
        var ana = await api.CreateUserAsync();

        var response = await ana.Client.PostAsJsonAsync("/conversations", new { userId = ana.Id });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_blocked_user_cannot_start_a_conversation()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        await ana.Client.PostAsync($"/users/{bea.Id}/block", null);

        var response = await bea.Client.PostAsJsonAsync("/conversations", new { userId = ana.Id });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_sent_message_shows_up_in_the_conversation()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var conversationId = await Start(ana, bea);

        var sent = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "  See you at 5  " });

        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        var messages = await bea.Client.GetFromJsonAsync<JsonElement>($"/conversations/{conversationId}/messages");
        var message = Assert.Single(messages.GetProperty("items").EnumerateArray());
        Assert.Equal("See you at 5", message.GetProperty("body").GetString());
        Assert.Equal(ana.Id, message.GetProperty("senderId").GetGuid());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_message_is_rejected(string body)
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var conversationId = await Start(ana, bea);

        var response = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_message_over_2000_characters_is_rejected()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var conversationId = await Start(ana, bea);

        var response = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = new string('a', 2001) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Someone_outside_the_conversation_cannot_send_or_read_messages()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var stranger = await api.CreateUserAsync();
        var conversationId = await Start(ana, bea);

        var sent = await stranger.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "Hi" });
        var read = await stranger.Client.GetAsync($"/conversations/{conversationId}/messages");

        Assert.Equal(HttpStatusCode.NotFound, sent.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
    }

    [Fact]
    public async Task A_message_to_someone_who_does_not_accept_messages_is_rejected()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var conversationId = await Start(ana, bea);
        await api.UseDbAsync(db => db.Users
            .Where(x => x.Id == bea.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(u => u.MessagePermission, CampusApi.Data.Enums.Users.MessagePermissionEnum.Nobody)));

        var response = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "Hi" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Connected_people_can_message_each_other_even_when_messages_are_off()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var conversationId = await Start(ana, bea);
        await api.UseDbAsync(async db =>
        {
            await db.Users.Where(x => x.Id == bea.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.MessagePermission, CampusApi.Data.Enums.Users.MessagePermissionEnum.Nobody));
            db.ConnectionRequests.Add(new ConnectionRequest
            {
                Id = Guid.NewGuid(),
                RequesterUserId = ana.Id,
                ReceiverUserId = bea.Id,
                Status = CampusApi.Data.Enums.Connections.ConnectionRequestStatusEnum.Accepted
            });
            await db.SaveChangesAsync();
        });

        var response = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "Hi" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
