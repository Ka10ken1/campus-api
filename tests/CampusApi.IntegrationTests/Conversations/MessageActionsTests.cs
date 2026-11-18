using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.Connections;
using CampusApi.IntegrationTests.Infrastructure;

namespace CampusApi.IntegrationTests.Conversations;

[Collection(ApiCollection.Name)]
public class MessageActionsTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<Guid> Start(TestUser from, TestUser with) =>
        (await Json(await from.Client.PostAsJsonAsync("/conversations", new { userId = with.Id }))).GetProperty("id").GetGuid();

    private static async Task<Guid> Send(TestUser from, Guid conversationId, string body, Guid? replyToMessageId = null) =>
        (await Json(await from.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body, replyToMessageId }))).GetProperty("id").GetGuid();

    private static async Task<JsonElement> Messages(TestUser user, Guid conversationId) =>
        (await Json(await user.Client.GetAsync($"/conversations/{conversationId}/messages?limit=50"))).GetProperty("items");

    private static JsonElement Find(JsonElement items, Guid id) =>
        items.EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == id);

    private async Task<(TestUser Ana, TestUser Bea, Guid ConversationId)> ChatAsync()
    {
        var ana = await api.CreateUserAsync("Ana");
        var bea = await api.CreateUserAsync("Bea");

        return (ana, bea, await Start(ana, bea));
    }

    [Fact]
    public async Task A_reply_carries_a_preview_of_the_message_it_answers()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var question = await Send(ana, conversationId, "Who has the lecture notes?");

        var answer = await Send(bea, conversationId, "I do", question);

        var replyTo = Find(await Messages(ana, conversationId), answer).GetProperty("replyTo");
        Assert.Equal(question, replyTo.GetProperty("id").GetGuid());
        Assert.Equal(ana.Id, replyTo.GetProperty("senderId").GetGuid());
        Assert.Equal("Who has the lecture notes?", replyTo.GetProperty("body").GetString());
        Assert.False(replyTo.GetProperty("isDeleted").GetBoolean());
    }

    [Fact]
    public async Task Long_messages_are_shortened_in_reply_previews()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var question = await Send(ana, conversationId, new string('a', 500));

        var answer = await Send(bea, conversationId, "Same", question);

        Assert.Equal(200, Find(await Messages(ana, conversationId), answer).GetProperty("replyTo").GetProperty("body").GetString()!.Length);
    }

    [Fact]
    public async Task You_cannot_reply_to_a_message_from_another_conversation()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var cara = await api.CreateUserAsync("Cara");
        var otherConversation = await Start(ana, cara);
        var elsewhere = await Send(ana, otherConversation, "Hi Cara");

        var response = await bea.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "?", replyToMessageId = elsewhere });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Editing_changes_the_text_and_marks_the_message_edited()
    {
        var (ana, _, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "See you at 5");

        var edited = await Json(await ana.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}", new { body = "See you at 6" }));

        Assert.Equal("See you at 6", edited.GetProperty("body").GetString());
        Assert.NotEqual(JsonValueKind.Null, edited.GetProperty("editedAt").ValueKind);
    }

    [Fact]
    public async Task Saving_the_same_text_does_not_mark_the_message_edited()
    {
        var (ana, _, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Hello");

        var edited = await Json(await ana.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}", new { body = " Hello " }));

        Assert.Equal(JsonValueKind.Null, edited.GetProperty("editedAt").ValueKind);
    }

    [Fact]
    public async Task You_cannot_edit_or_delete_someone_elses_message()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Mine");

        var edit = await bea.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}", new { body = "Not yours" });
        var delete = await bea.Client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}");

        Assert.Equal(HttpStatusCode.Forbidden, edit.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Deleting_leaves_a_placeholder_without_the_text_or_reactions()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Oops, wrong chat");
        await Json(await bea.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}/reaction", new { reaction = "Laugh" }));

        await Json(await ana.Client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}"));

        var message = Find(await Messages(bea, conversationId), messageId);
        Assert.True(message.GetProperty("isDeleted").GetBoolean());
        Assert.Equal("", message.GetProperty("body").GetString());
        Assert.Empty(message.GetProperty("reactions").EnumerateArray());
    }

    [Fact]
    public async Task Replies_to_a_deleted_message_show_it_was_deleted()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var question = await Send(ana, conversationId, "Secret");
        var answer = await Send(bea, conversationId, "Ok", question);

        await Json(await ana.Client.DeleteAsync($"/conversations/{conversationId}/messages/{question}"));

        var replyTo = Find(await Messages(bea, conversationId), answer).GetProperty("replyTo");
        Assert.True(replyTo.GetProperty("isDeleted").GetBoolean());
        Assert.Equal("", replyTo.GetProperty("body").GetString());
    }

    [Fact]
    public async Task A_deleted_message_cannot_be_edited_replied_to_or_reported()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Gone soon");
        await Json(await ana.Client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}"));

        var edit = await ana.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}", new { body = "Back" });
        var reply = await bea.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "?", replyToMessageId = messageId });
        var report = await bea.Client.PostAsJsonAsync("/reports", new { messageId, reason = "Spam" });

        Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, report.StatusCode);
    }

    [Fact]
    public async Task Each_person_has_at_most_one_reaction_per_message()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Exam passed!");

        await Json(await bea.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}/reaction", new { reaction = "Like" }));
        await Json(await ana.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}/reaction", new { reaction = "Thanks" }));
        var changed = await Json(await bea.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}/reaction", new { reaction = "Love" }));

        var reactions = changed.GetProperty("reactions").EnumerateArray()
            .Select(x => (x.GetProperty("userId").GetGuid(), x.GetProperty("reaction").GetString()))
            .ToList();
        Assert.Equal(2, reactions.Count);
        Assert.Contains((bea.Id, "Love"), reactions);
        Assert.Contains((ana.Id, "Thanks"), reactions);
    }

    [Fact]
    public async Task Removing_a_reaction_takes_away_only_your_own()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Exam passed!");
        await Json(await ana.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}/reaction", new { reaction = "Like" }));
        await Json(await bea.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}/reaction", new { reaction = "Like" }));

        var removed = await Json(await bea.Client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}/reaction"));

        var reaction = Assert.Single(removed.GetProperty("reactions").EnumerateArray());
        Assert.Equal(ana.Id, reaction.GetProperty("userId").GetGuid());
    }

    [Fact]
    public async Task Only_the_offered_reactions_are_accepted()
    {
        var (ana, _, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Hi");

        var response = await ana.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}/reaction", new { reaction = "Pizza" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task You_cannot_react_after_being_blocked()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Hi");
        await api.UseDbAsync(async db =>
        {
            db.BlockedUsers.Add(new BlockedUser { UserId = ana.Id, BlockedUserId = bea.Id });
            await db.SaveChangesAsync();
        });

        var response = await bea.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}/reaction", new { reaction = "Like" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Outsiders_cannot_touch_messages_in_a_conversation()
    {
        var (ana, _, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Private");
        var eve = await api.CreateUserAsync("Eve");

        var react = await eve.Client.PutAsJsonAsync($"/conversations/{conversationId}/messages/{messageId}/reaction", new { reaction = "Like" });
        var delete = await eve.Client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}");

        Assert.Equal(HttpStatusCode.NotFound, react.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task The_chat_list_shows_when_the_last_message_was_deleted()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var messageId = await Send(ana, conversationId, "Never mind");

        await Json(await ana.Client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}"));

        var conversation = (await Json(await bea.Client.GetAsync("/conversations"))).EnumerateArray()
            .Single(x => x.GetProperty("id").GetGuid() == conversationId);
        Assert.True(conversation.GetProperty("lastMessage").GetProperty("isDeleted").GetBoolean());
    }
}
