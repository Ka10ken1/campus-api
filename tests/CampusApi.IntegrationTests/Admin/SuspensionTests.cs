using System.Net;
using System.Text.Json;
using CampusApi.Data.Enums.Moderation;
using CampusApi.Data.Enums.Users;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Admin;

[Collection(ApiCollection.Name)]
public class SuspensionTests(ApiFixture api)
{
    private static Task<HttpResponseMessage> Suspend(TestUser admin, Guid userId, string? note = null) =>
        admin.Client.PostAsJsonAsync($"/admin/users/{userId}/suspend", new { note });

    private async Task<HttpResponseMessage> SignInAsync(string subject) =>
        await api.CreateAnonymousClient().PostAsJsonAsync("/auth/external", new { provider = "Google", idToken = subject });

    [Fact]
    public async Task Unsuspending_keeps_an_account_deactivated_if_it_was_before()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.PostAsync("/users/me/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Suspend(admin, user.Id, "Spam")).StatusCode);

        var response = await admin.Client.PostAsync($"/admin/users/{user.Id}/unsuspend", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var stored = await api.UseDbAsync(db => db.Users.IgnoreQueryFilters().SingleAsync(x => x.Id == user.Id));
        Assert.Equal(UserStatusEnum.Deactivated, stored.StatusId);
    }

    [Fact]
    public async Task Suspending_a_user_hides_the_account_and_records_the_time()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();

        var response = await Suspend(admin, user.Id, "Repeated harassment");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var stored = await api.UseDbAsync(db => db.Users.IgnoreQueryFilters().SingleAsync(x => x.Id == user.Id));
        Assert.Equal(UserStatusEnum.Suspended, stored.StatusId);
    }

    [Fact]
    public async Task A_suspended_user_cannot_refresh_their_session()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        await Suspend(admin, user.Id);

        var response = await api.CreateAnonymousClient().PostAsJsonAsync("/auth/refresh", new { refreshToken = user.RefreshToken });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_suspended_users_unexpired_access_token_stops_working()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/conversations")).StatusCode);

        await Suspend(admin, user.Id);

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.Client.GetAsync("/conversations")).StatusCode);
    }

    [Fact]
    public async Task An_unsuspended_users_access_token_works_again()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        await Suspend(admin, user.Id);

        await admin.Client.PostAsync($"/admin/users/{user.Id}/unsuspend", null);

        Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/conversations")).StatusCode);
    }

    [Fact]
    public async Task All_of_the_users_sessions_are_revoked()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        await Suspend(admin, user.Id);

        var active = await api.UseDbAsync(db => db.RefreshTokens.CountAsync(x => x.UserId == user.Id && x.RevokedAt == null));

        Assert.Equal(0, active);
    }

    [Fact]
    public async Task A_suspended_user_cannot_sign_in_again_even_with_a_valid_google_token()
    {
        var admin = await api.CreateAdminAsync();
        var subject = $"person-{Guid.NewGuid():N}";
        var signedIn = await (await SignInAsync(subject)).Content.ReadFromJsonAsync<JsonElement>();
        var userId = await api.UseDbAsync(db => db.ExternalLogins.Where(x => x.Subject == subject).Select(x => x.UserId).SingleAsync());
        await Suspend(admin, userId);

        var response = await SignInAsync(subject);

        Assert.NotEqual(JsonValueKind.Null, signedIn.GetProperty("accessToken").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1, await api.UseDbAsync(db => db.ExternalLogins.CountAsync(x => x.Subject == subject)));
    }

    [Fact]
    public async Task A_suspended_user_does_not_come_back_by_signing_in_like_a_deactivated_one_does()
    {
        var admin = await api.CreateAdminAsync();
        var subject = $"person-{Guid.NewGuid():N}";
        await SignInAsync(subject);
        var userId = await api.UseDbAsync(db => db.ExternalLogins.Where(x => x.Subject == subject).Select(x => x.UserId).SingleAsync());
        await Suspend(admin, userId);

        await SignInAsync(subject);

        var stored = await api.UseDbAsync(db => db.Users.IgnoreQueryFilters().SingleAsync(x => x.Id == userId));
        Assert.Equal(UserStatusEnum.Suspended, stored.StatusId);
    }

    [Fact]
    public async Task A_deactivated_user_who_is_not_suspended_still_comes_back_by_signing_in()
    {
        var subject = $"person-{Guid.NewGuid():N}";
        await SignInAsync(subject);
        var userId = await api.UseDbAsync(db => db.ExternalLogins.Where(x => x.Subject == subject).Select(x => x.UserId).SingleAsync());
        await api.UseDbAsync(db => db.Users.Where(x => x.Id == userId).ExecuteUpdateAsync(x => x.SetProperty(u => u.StatusId, UserStatusEnum.Deactivated)));

        var response = await SignInAsync(subject);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(UserStatusEnum.Active, (await api.UseDbAsync(db => db.Users.IgnoreQueryFilters().SingleAsync(x => x.Id == userId))).StatusId);
    }

    [Fact]
    public async Task Suspending_is_written_to_the_audit_trail()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();

        await Suspend(admin, user.Id, "Repeated harassment");

        var action = await api.UseDbAsync(db => db.AdminActions.SingleAsync(x => x.TargetUserId == user.Id));
        Assert.Equal(admin.Id, action.AdminUserId);
        Assert.Equal(AdminActionTypeEnum.SuspendUser, action.Type);
        Assert.Equal("Repeated harassment", action.Note);
    }

    [Fact]
    public async Task An_admin_cannot_suspend_themselves()
    {
        var admin = await api.CreateAdminAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await Suspend(admin, admin.Id)).StatusCode);
    }

    [Fact]
    public async Task An_admin_cannot_suspend_another_admin()
    {
        var admin = await api.CreateAdminAsync();
        var other = await api.CreateAdminAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await Suspend(admin, other.Id)).StatusCode);
    }

    [Fact]
    public async Task Suspending_twice_is_a_conflict()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        await Suspend(admin, user.Id);

        Assert.Equal(HttpStatusCode.Conflict, (await Suspend(admin, user.Id)).StatusCode);
    }

    [Fact]
    public async Task Suspending_a_user_that_does_not_exist_is_not_found()
    {
        var admin = await api.CreateAdminAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await Suspend(admin, Guid.NewGuid())).StatusCode);
    }

    [Fact]
    public async Task Reports_about_a_suspended_user_are_still_listed_and_marked()
    {
        var admin = await api.CreateAdminAsync();
        var reported = await api.CreateUserAsync();
        await (await api.CreateUserAsync()).Client.PostAsJsonAsync("/reports", new { userId = reported.Id, reason = "Spam" });
        await Suspend(admin, reported.Id);

        var page = await (await admin.Client.GetAsync($"/admin/reports?reportedUserId={reported.Id}")).Content.ReadFromJsonAsync<JsonElement>();

        var report = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.True(report.GetProperty("reportedUserSuspended").GetBoolean());
    }

    [Fact]
    public async Task Unsuspending_lets_the_user_sign_in_again()
    {
        var admin = await api.CreateAdminAsync();
        var subject = $"person-{Guid.NewGuid():N}";
        await SignInAsync(subject);
        var userId = await api.UseDbAsync(db => db.ExternalLogins.Where(x => x.Subject == subject).Select(x => x.UserId).SingleAsync());
        await Suspend(admin, userId);

        var response = await admin.Client.PostAsync($"/admin/users/{userId}/unsuspend", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(subject)).StatusCode);
        var stored = await api.UseDbAsync(db => db.Users.SingleAsync(x => x.Id == userId));
        Assert.Equal(UserStatusEnum.Active, stored.StatusId);
    }

    [Fact]
    public async Task Unsuspending_is_written_to_the_audit_trail()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        await Suspend(admin, user.Id);

        await admin.Client.PostAsync($"/admin/users/{user.Id}/unsuspend", null);

        Assert.Equal(1, await api.UseDbAsync(db => db.AdminActions.CountAsync(x => x.TargetUserId == user.Id && x.Type == AdminActionTypeEnum.UnsuspendUser)));
    }

    [Fact]
    public async Task Unsuspending_someone_who_is_not_suspended_is_a_conflict()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();

        Assert.Equal(HttpStatusCode.Conflict, (await admin.Client.PostAsync($"/admin/users/{user.Id}/unsuspend", null)).StatusCode);
    }

    [Fact]
    public async Task Unsuspending_a_user_that_does_not_exist_is_not_found()
    {
        var admin = await api.CreateAdminAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Client.PostAsync($"/admin/users/{Guid.NewGuid()}/unsuspend", null)).StatusCode);
    }
}
