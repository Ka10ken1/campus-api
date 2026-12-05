extern alias worker;

using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.Auth;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Auth;
using CampusApi.Data.Enums.Connections;
using CampusApi.Data.Enums.Files;
using CampusApi.Data.Enums.Messaging;
using CampusApi.Data.Enums.Users;
using CampusApi.IntegrationTests.Infrastructure;
using CampusApi.Storage;
using worker::CampusApi.Worker.Features.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusApi.IntegrationTests.Users;

[Collection(ApiCollection.Name)]
public class AccountDeletionTests(ApiFixture api)
{
    private sealed class ShiftedTimeProvider(TimeSpan offset) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow + offset;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<(TestUser User, string Subject)> CreateSignedUpUserAsync(string displayName)
    {
        var user = await api.CreateUserAsync(displayName);
        var subject = Guid.NewGuid().ToString("N");

        await api.UseDbAsync(async db =>
        {
            db.ExternalLogins.Add(new ExternalLogin { Id = Guid.NewGuid(), UserId = user.Id, Provider = AuthProviderEnum.Google, Subject = subject });
            await db.SaveChangesAsync();
        });

        return (user, subject);
    }

    private async Task ConnectAsync(TestUser first, TestUser second)
    {
        await api.UseDbAsync(async db =>
        {
            db.ConnectionRequests.Add(new ConnectionRequest { Id = Guid.NewGuid(), RequesterUserId = first.Id, ReceiverUserId = second.Id, Status = ConnectionRequestStatusEnum.Accepted });
            await db.SaveChangesAsync();
        });
    }

    private Task<HttpResponseMessage> SignInAsync(string subject) =>
        api.CreateAnonymousClient().PostAsJsonAsync("/auth/external", new { provider = "Google", idToken = subject });

    private static async Task DeleteAccountAsync(TestUser user) =>
        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync("/users/me")).StatusCode);

    private Task RunCleanupAsync(TimeSpan after) =>
        api.UseDbAsync(db => new DeletedAccountsCleanupJob(db, api.Storage, new ShiftedTimeProvider(after), NullLogger<DeletedAccountsCleanupJob>.Instance)
            .RunAsync(CancellationToken.None));

    private static readonly TimeSpan AfterGracePeriod = DeletedAccountsCleanupJob.GracePeriod + TimeSpan.FromDays(1);

    [Fact]
    public async Task Signing_in_during_the_grace_period_restores_the_account()
    {
        var (user, subject) = await CreateSignedUpUserAsync("Ana");
        var (university, _) = await Seed.UniversityAsync(api);
        var universityEmail = await Seed.VerifiedEmailAsync(api, user, university);
        await DeleteAccountAsync(user);

        var tokens = await Json(await SignInAsync(subject));

        var stored = await api.UseDbAsync(db => db.Users.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == user.Id));
        Assert.Equal(UserStatusEnum.Active, stored.StatusId);
        Assert.True(await api.UseDbAsync(db => db.UniversityEmails.AnyAsync(x => x.Id == universityEmail.Id)));

        var client = api.CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/conversations")).StatusCode);
    }

    [Fact]
    public async Task Restoring_an_account_deleted_while_suspended_keeps_the_suspension()
    {
        var (user, subject) = await CreateSignedUpUserAsync("Ana");
        await api.UseDbAsync(async db =>
        {
            db.UserStatusHistories.Add(new UserStatusHistory { UserId = user.Id, StatusId = UserStatusEnum.Suspended, CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-1) });
            db.UserStatusHistories.Add(new UserStatusHistory { UserId = user.Id, StatusId = UserStatusEnum.PendingDeletion, CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
            await db.Users.Where(x => x.Id == user.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.StatusId, UserStatusEnum.PendingDeletion));
        });

        var response = await SignInAsync(subject);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var stored = await api.UseDbAsync(db => db.Users.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == user.Id));
        Assert.Equal(UserStatusEnum.Suspended, stored.StatusId);
    }

    [Fact]
    public async Task Restoring_leaves_a_university_email_someone_else_verified_in_the_meantime()
    {
        var (user, subject) = await CreateSignedUpUserAsync("Ana");
        var other = await api.CreateUserAsync("Bea");
        var (university, _) = await Seed.UniversityAsync(api);
        var universityEmail = await Seed.VerifiedEmailAsync(api, user, university);
        await DeleteAccountAsync(user);

        await api.UseDbAsync(async db =>
        {
            db.UniversityEmails.Add(new CampusApi.Data.Entities.Universities.UniversityEmail
            {
                Id = Guid.NewGuid(),
                UserId = other.Id,
                UniversityId = university.Id,
                Email = universityEmail.Email,
                NormalizedEmail = universityEmail.NormalizedEmail,
                VerifiedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        });

        await Json(await SignInAsync(subject));

        Assert.False(await api.UseDbAsync(db => db.UniversityEmails.AnyAsync(x => x.Id == universityEmail.Id)));
    }

    [Fact]
    public async Task The_cleanup_leaves_accounts_still_in_their_grace_period_alone()
    {
        var (user, _) = await CreateSignedUpUserAsync("Ana");
        await DeleteAccountAsync(user);

        await RunCleanupAsync(DeletedAccountsCleanupJob.GracePeriod - TimeSpan.FromDays(1));

        var stored = await api.UseDbAsync(db => db.Users.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == user.Id));
        Assert.Equal(UserStatusEnum.PendingDeletion, stored.StatusId);
        Assert.Equal("Ana", stored.DisplayName);
        Assert.True(await api.UseDbAsync(db => db.ExternalLogins.AnyAsync(x => x.UserId == user.Id)));
    }

    [Fact]
    public async Task After_the_grace_period_the_account_is_erased()
    {
        var (user, subject) = await CreateSignedUpUserAsync("Ana");
        var friend = await api.CreateUserAsync("Bea");
        await ConnectAsync(user, friend);
        var (university, _) = await Seed.UniversityAsync(api);
        await Seed.VerifiedEmailAsync(api, user, university);
        await api.UseDbAsync(db => db.Users
            .Where(x => x.Id == user.Id)
            .ExecuteUpdateAsync(x => x
                .SetProperty(u => u.Email, "ana@example.com")
                .SetProperty(u => u.Bio, "Second year CS")
                .SetProperty(u => u.Interests, new List<string> { "chess" })));

        var conversationId = (await Json(await user.Client.PostAsJsonAsync("/conversations", new { userId = friend.Id }))).GetProperty("id").GetGuid();
        var fileId = await api.UploadAsync(user, ApiFixture.JpegBytes);
        var messageId = (await Json(await user.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "my notes", attachmentFileId = fileId })))
            .GetProperty("id").GetGuid();
        var file = await api.UseDbAsync(db => db.FileObjects.AsNoTracking().Include(x => x.Bucket).SingleAsync(x => x.Id == fileId));
        Assert.True(api.Storage.Exists(FileBucketKeys.ChatFiles, file.StorageKey));

        await DeleteAccountAsync(user);
        await RunCleanupAsync(AfterGracePeriod);

        var stored = await api.UseDbAsync(db => db.Users.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == user.Id));
        Assert.Equal(UserStatusEnum.Erased, stored.StatusId);
        Assert.Equal(DeletedAccountsCleanupJob.ErasedDisplayName, stored.DisplayName);
        Assert.Null(stored.Email);
        Assert.Null(stored.Bio);
        Assert.Empty(stored.Interests);

        await api.UseDbAsync(async db =>
        {
            Assert.False(await db.ExternalLogins.AnyAsync(x => x.UserId == user.Id));
            Assert.False(await db.RefreshTokens.AnyAsync(x => x.UserId == user.Id));
            Assert.False(await db.UniversityEmails.IgnoreQueryFilters().AnyAsync(x => x.UserId == user.Id));
            Assert.False(await db.ConnectionRequests.AnyAsync(x => x.RequesterUserId == user.Id || x.ReceiverUserId == user.Id));

            var message = await db.Messages.AsNoTracking().SingleAsync(x => x.Id == messageId);
            Assert.Equal(string.Empty, message.Body);
            Assert.NotNull(message.DeletedAt);
            Assert.Null(message.AttachmentFileId);

            Assert.Equal(FileStatusEnum.Deleted, await db.FileObjects.Where(x => x.Id == fileId).Select(x => x.Status).SingleAsync());
            Assert.True(await db.ConversationParticipants.AnyAsync(x => x.ConversationId == conversationId && x.UserId == friend.Id));
        });
        Assert.False(api.Storage.Exists(FileBucketKeys.ChatFiles, file.StorageKey));

        var conversations = await Json(await friend.Client.GetAsync("/conversations"));
        var otherUser = conversations.EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == conversationId).GetProperty("otherUser");
        Assert.Equal(DeletedAccountsCleanupJob.ErasedDisplayName, otherUser.GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task Signing_in_after_the_account_was_erased_creates_a_new_account()
    {
        var (user, subject) = await CreateSignedUpUserAsync("Ana");
        await DeleteAccountAsync(user);
        await RunCleanupAsync(AfterGracePeriod);

        await Json(await SignInAsync(subject));

        var userId = await api.UseDbAsync(db => db.ExternalLogins.Where(x => x.Subject == subject).Select(x => x.UserId).SingleAsync());
        Assert.NotEqual(user.Id, userId);
    }

    [Fact]
    public async Task An_erased_group_owner_hands_the_group_to_the_longest_standing_member()
    {
        var (owner, _) = await CreateSignedUpUserAsync("Owner");
        var first = await api.CreateUserAsync("First");
        var second = await api.CreateUserAsync("Second");
        await ConnectAsync(owner, first);
        await ConnectAsync(owner, second);
        var groupId = (await Json(await owner.Client.PostAsJsonAsync("/groups", new { name = "Algorithms", memberIds = new[] { first.Id } }))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.PostAsJsonAsync($"/groups/{groupId}/members", new { userIds = new[] { second.Id } })).StatusCode);

        await DeleteAccountAsync(owner);
        await RunCleanupAsync(AfterGracePeriod);

        var members = await api.UseDbAsync(db => db.ConversationParticipants
            .Where(x => x.ConversationId == groupId)
            .Select(x => new { x.UserId, x.Role })
            .ToListAsync());
        Assert.DoesNotContain(members, x => x.UserId == owner.Id);
        Assert.Equal(ParticipantRoleEnum.Owner, members.Single(x => x.UserId == first.Id).Role);
        Assert.Equal(ParticipantRoleEnum.Member, members.Single(x => x.UserId == second.Id).Role);
    }

    [Fact]
    public async Task A_group_left_without_members_is_removed_with_its_files()
    {
        var (owner, _) = await CreateSignedUpUserAsync("Owner");
        var (member, _) = await CreateSignedUpUserAsync("Member");
        await ConnectAsync(owner, member);
        var groupId = (await Json(await owner.Client.PostAsJsonAsync("/groups", new { name = "Algorithms", memberIds = new[] { member.Id } }))).GetProperty("id").GetGuid();
        var fileId = await api.UploadAsync(member, ApiFixture.JpegBytes);
        await Json(await member.Client.PostAsJsonAsync($"/conversations/{groupId}/messages", new { attachmentFileId = fileId }));
        var storageKey = await api.UseDbAsync(db => db.FileObjects.Where(x => x.Id == fileId).Select(x => x.StorageKey).SingleAsync());

        await DeleteAccountAsync(owner);
        await DeleteAccountAsync(member);
        await RunCleanupAsync(AfterGracePeriod);

        Assert.False(await api.UseDbAsync(db => db.Conversations.AnyAsync(x => x.Id == groupId)));
        Assert.False(api.Storage.Exists(FileBucketKeys.ChatFiles, storageKey));
    }
}
