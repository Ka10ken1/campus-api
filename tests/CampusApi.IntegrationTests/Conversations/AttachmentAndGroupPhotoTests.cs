using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums.Connections;
using CampusApi.Data.Enums.Files;
using CampusApi.IntegrationTests.Infrastructure;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Conversations;

[Collection(ApiCollection.Name)]
public class AttachmentAndGroupPhotoTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<(TestUser Ana, TestUser Bea, Guid ConversationId)> ChatAsync()
    {
        var ana = await api.CreateUserAsync("Ana");
        var bea = await api.CreateUserAsync("Bea");
        var conversation = await Json(await ana.Client.PostAsJsonAsync("/conversations", new { userId = bea.Id }));

        return (ana, bea, conversation.GetProperty("id").GetGuid());
    }

    private async Task<(TestUser Owner, TestUser Member, Guid GroupId)> GroupAsync()
    {
        var owner = await api.CreateUserAsync("Owner");
        var member = await api.CreateUserAsync("Member");
        await api.UseDbAsync(async db =>
        {
            db.ConnectionRequests.Add(new ConnectionRequest { Id = Guid.NewGuid(), RequesterUserId = owner.Id, ReceiverUserId = member.Id, Status = ConnectionRequestStatusEnum.Accepted });
            await db.SaveChangesAsync();
        });
        var group = await Json(await owner.Client.PostAsJsonAsync("/groups", new { name = "Algorithms", memberIds = new[] { member.Id } }));

        return (owner, member, group.GetProperty("id").GetGuid());
    }

    private Task<(string? Bucket, string StorageKey, FileStatusEnum Status)> FileAsync(Guid fileId) =>
        api.UseDbAsync(db => db.FileObjects
            .Where(x => x.Id == fileId)
            .Select(x => new ValueTuple<string?, string, FileStatusEnum>(x.Bucket == null ? null : x.Bucket.Key, x.StorageKey, x.Status))
            .SingleAsync());

    private Task<Guid> ConversationStoreAsync(Guid conversationId) =>
        api.UseDbAsync(db => db.Conversations.Where(x => x.Id == conversationId).Select(x => x.MediaStoreId).SingleAsync());

    [Fact]
    public async Task Uploading_needs_no_bucket_and_reveals_no_storage_details()
    {
        var ana = await api.CreateUserAsync();

        var slot = await Json(await ana.Client.PostAsJsonAsync("/files", new { fileName = "a.jpg", contentType = "image/jpeg", sizeBytes = 100 }));

        Assert.False(slot.TryGetProperty("mediaStoreId", out _));
        Assert.False(slot.TryGetProperty("bucket", out _));
        Assert.False(string.IsNullOrEmpty(slot.GetProperty("uploadUrl").GetString()));
    }

    [Fact]
    public async Task Unsupported_files_are_refused_before_upload()
    {
        var ana = await api.CreateUserAsync();
        await Seed.ProAsync(api, ana);

        var exe = await ana.Client.PostAsJsonAsync("/files", new { fileName = "a.exe", contentType = "application/x-msdownload", sizeBytes = 100 });
        var huge = await ana.Client.PostAsJsonAsync("/files", new { fileName = "a.pdf", contentType = "application/pdf", sizeBytes = 50L * 1024 * 1024 + 1 });
        var withinLimit = await ana.Client.PostAsJsonAsync("/files", new { fileName = "a.pdf", contentType = "application/pdf", sizeBytes = 50L * 1024 * 1024 });

        Assert.Equal(HttpStatusCode.BadRequest, exe.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, huge.StatusCode);
        Assert.Equal(HttpStatusCode.OK, withinLimit.StatusCode);
    }

    [Fact]
    public async Task A_file_whose_contents_do_not_match_its_type_is_rejected_on_completion()
    {
        var ana = await api.CreateUserAsync();
        var slot = await Json(await ana.Client.PostAsJsonAsync("/files", new { fileName = "a.jpg", contentType = "image/jpeg", sizeBytes = 5 }));
        var fileId = slot.GetProperty("fileId").GetGuid();
        var (_, key, _) = await FileAsync(fileId);
        api.Storage.Put(FileBucketKeys.Staging, key, "hello"u8.ToArray(), "image/jpeg");

        var complete = await ana.Client.PostAsync($"/files/{fileId}/complete", null);

        Assert.Equal(HttpStatusCode.BadRequest, complete.StatusCode);
        Assert.False(api.Storage.Exists(FileBucketKeys.Staging, key));
    }

    [Fact]
    public async Task A_file_larger_than_the_declared_size_is_rejected_on_completion()
    {
        var ana = await api.CreateUserAsync();
        var slot = await Json(await ana.Client.PostAsJsonAsync("/files", new { fileName = "a.jpg", contentType = "image/jpeg", sizeBytes = 10 }));
        var fileId = slot.GetProperty("fileId").GetGuid();
        var (_, key, _) = await FileAsync(fileId);
        api.Storage.Put(FileBucketKeys.Staging, key, [..ApiFixture.JpegBytes, ..new byte[1000]], "image/jpeg");

        var complete = await ana.Client.PostAsync($"/files/{fileId}/complete", null);

        Assert.Equal(HttpStatusCode.BadRequest, complete.StatusCode);
        Assert.False(api.Storage.Exists(FileBucketKeys.Staging, key));
    }

    [Fact]
    public async Task Sending_a_photo_moves_it_into_the_chat_and_returns_a_link()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var fileId = await api.UploadAsync(ana, ApiFixture.JpegBytes);
        var (_, stagedKey, _) = await FileAsync(fileId);

        var sent = await Json(await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "Today's board", attachmentFileId = fileId }));

        var attachment = sent.GetProperty("attachment");
        Assert.Equal(fileId, attachment.GetProperty("fileId").GetGuid());
        Assert.Equal("image/jpeg", attachment.GetProperty("contentType").GetString());
        Assert.Equal("board.jpg", attachment.GetProperty("fileName").GetString());
        Assert.False(string.IsNullOrEmpty(attachment.GetProperty("url").GetString()));
        Assert.False(attachment.TryGetProperty("storageKey", out _));

        var (bucket, key, _) = await FileAsync(fileId);
        Assert.Equal(FileBucketKeys.ChatFiles, bucket);
        Assert.StartsWith($"{await ConversationStoreAsync(conversationId)}/", key);
        Assert.True(api.Storage.Exists(FileBucketKeys.ChatFiles, key));
        Assert.False(api.Storage.Exists(FileBucketKeys.Staging, stagedKey));

        var listed = (await Json(await bea.Client.GetAsync($"/conversations/{conversationId}/messages"))).GetProperty("items")[0];
        Assert.False(string.IsNullOrEmpty(listed.GetProperty("attachment").GetProperty("url").GetString()));
    }

    [Fact]
    public async Task A_file_can_be_sent_without_text_but_a_message_needs_one_or_the_other()
    {
        var (ana, _, conversationId) = await ChatAsync();
        var fileId = await api.UploadAsync(ana, ApiFixture.PdfBytes, "application/pdf", "notes.pdf");

        var withFile = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { attachmentFileId = fileId });
        var empty = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = " " });

        Assert.Equal("", (await Json(withFile)).GetProperty("body").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
    }

    [Fact]
    public async Task A_file_can_only_be_used_once_and_only_by_its_uploader()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var beasFile = await api.UploadAsync(bea, ApiFixture.JpegBytes);
        var fileId = await api.UploadAsync(ana, ApiFixture.JpegBytes);
        await Json(await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { attachmentFileId = fileId }));

        var someoneElses = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { attachmentFileId = beasFile });
        var again = await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { attachmentFileId = fileId });
        var asAvatar = await ana.Client.PutAsJsonAsync("/users/me/avatar", new { fileId });

        Assert.Equal(HttpStatusCode.NotFound, someoneElses.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, asAvatar.StatusCode);
    }

    [Fact]
    public async Task Deleting_a_message_deletes_its_file()
    {
        var (ana, _, conversationId) = await ChatAsync();
        var fileId = await api.UploadAsync(ana, ApiFixture.JpegBytes);
        var messageId = (await Json(await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { attachmentFileId = fileId }))).GetProperty("id").GetGuid();
        var (_, key, _) = await FileAsync(fileId);

        var deleted = await Json(await ana.Client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}"));

        Assert.Equal(JsonValueKind.Null, deleted.GetProperty("attachment").ValueKind);
        Assert.Equal(FileStatusEnum.Deleted, (await FileAsync(fileId)).Status);
        Assert.False(api.Storage.Exists(FileBucketKeys.ChatFiles, key));
    }

    [Fact]
    public async Task The_chat_list_knows_the_last_message_is_a_photo()
    {
        var (ana, bea, conversationId) = await ChatAsync();
        var fileId = await api.UploadAsync(ana, ApiFixture.JpegBytes);
        await Json(await ana.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { attachmentFileId = fileId }));

        var conversation = (await Json(await bea.Client.GetAsync("/conversations"))).EnumerateArray()
            .Single(x => x.GetProperty("id").GetGuid() == conversationId);

        Assert.Equal("image/jpeg", conversation.GetProperty("lastMessage").GetProperty("attachment").GetProperty("contentType").GetString());
        Assert.False(conversation.TryGetProperty("mediaStoreId", out _));
    }

    [Fact]
    public async Task The_owner_can_set_and_remove_the_group_photo()
    {
        var (owner, member, groupId) = await GroupAsync();
        var fileId = await api.UploadAsync(owner, ApiFixture.JpegBytes);

        var withPhoto = await Json(await owner.Client.PutAsJsonAsync($"/groups/{groupId}/photo", new { fileId }));

        var photoUrl = withPhoto.GetProperty("photoUrl").GetString();
        Assert.False(string.IsNullOrEmpty(photoUrl));
        var (bucket, key, _) = await FileAsync(fileId);
        Assert.Equal(FileBucketKeys.Avatars, bucket);
        Assert.StartsWith($"{await ConversationStoreAsync(groupId)}/", key);
        var listed = (await Json(await member.Client.GetAsync("/conversations"))).EnumerateArray()
            .Single(x => x.GetProperty("id").GetGuid() == groupId);
        Assert.Equal(photoUrl, listed.GetProperty("photoUrl").GetString());

        var removed = await Json(await owner.Client.DeleteAsync($"/groups/{groupId}/photo"));

        Assert.Equal(JsonValueKind.Null, removed.GetProperty("photoUrl").ValueKind);
        Assert.False(api.Storage.Exists(FileBucketKeys.Avatars, key));
    }

    [Fact]
    public async Task Members_cannot_change_the_group_photo()
    {
        var (_, member, groupId) = await GroupAsync();
        var fileId = await api.UploadAsync(member, ApiFixture.JpegBytes);

        var response = await member.Client.PutAsJsonAsync($"/groups/{groupId}/photo", new { fileId });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_pdf_cannot_be_a_group_photo()
    {
        var (owner, _, groupId) = await GroupAsync();
        var fileId = await api.UploadAsync(owner, ApiFixture.PdfBytes, "application/pdf", "notes.pdf");

        var response = await owner.Client.PutAsJsonAsync($"/groups/{groupId}/photo", new { fileId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Setting_an_avatar_moves_the_photo_into_my_own_store()
    {
        var ana = await api.CreateUserAsync();
        var fileId = await api.UploadAsync(ana, ApiFixture.JpegBytes);

        var me = await Json(await ana.Client.PutAsJsonAsync("/users/me/avatar", new { fileId }));

        var store = await api.UseDbAsync(db => db.Users.Where(x => x.Id == ana.Id).Select(x => x.MediaStoreId).SingleAsync());
        var (bucket, key, _) = await FileAsync(fileId);
        Assert.Equal(FileBucketKeys.Avatars, bucket);
        Assert.StartsWith($"{store}/", key);
        Assert.Equal(api.Storage.GetPublicUrl(FileBucketKeys.Avatars, key), me.GetProperty("avatarUrl").GetString());
    }

    [Fact]
    public async Task Deleting_a_group_deletes_its_photo_and_attachments()
    {
        var (owner, _, groupId) = await GroupAsync();
        var photo = await api.UploadAsync(owner, ApiFixture.JpegBytes);
        var attachment = await api.UploadAsync(owner, ApiFixture.PdfBytes, "application/pdf", "notes.pdf");
        await Json(await owner.Client.PutAsJsonAsync($"/groups/{groupId}/photo", new { fileId = photo }));
        await Json(await owner.Client.PostAsJsonAsync($"/conversations/{groupId}/messages", new { attachmentFileId = attachment }));
        var (_, photoKey, _) = await FileAsync(photo);
        var (_, attachmentKey, _) = await FileAsync(attachment);

        var response = await owner.Client.DeleteAsync($"/groups/{groupId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(FileStatusEnum.Deleted, (await FileAsync(photo)).Status);
        Assert.Equal(FileStatusEnum.Deleted, (await FileAsync(attachment)).Status);
        Assert.False(api.Storage.Exists(FileBucketKeys.Avatars, photoKey));
        Assert.False(api.Storage.Exists(FileBucketKeys.ChatFiles, attachmentKey));
    }
}
