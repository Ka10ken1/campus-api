using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Enums.Moderation;
using CampusApi.Data.Enums.ServiceTiers;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.ServiceTiers;

[Collection(ApiCollection.Name)]
public class ServiceTierTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static JsonElement Feature(JsonElement features, string feature) =>
        features.EnumerateArray().Single(x => x.GetProperty("feature").GetString() == feature);

    private static async Task<JsonElement> CurrentTier(TestUser user) =>
        await Json(await user.Client.GetAsync("/users/info/service-tier"));

    [Fact]
    public async Task Both_tiers_are_listed_with_their_limits()
    {
        var user = await api.CreateUserAsync();

        var tiers = (await Json(await user.Client.GetAsync("/service-tiers"))).EnumerateArray().ToList();

        Assert.Equal(["Free", "Pro"], tiers.Select(x => x.GetProperty("id").GetString()));
        var free = tiers[0].GetProperty("limits");
        var pro = tiers[1].GetProperty("limits");
        Assert.False(Feature(free, "CrossUniversityDiscovery").GetProperty("isEnabled").GetBoolean());
        Assert.True(Feature(pro, "CrossUniversityDiscovery").GetProperty("isEnabled").GetBoolean());
        Assert.Equal(10, Feature(free, "DailyConnectionRequests").GetProperty("limit").GetInt64());
        Assert.Equal(50, Feature(pro, "DailyConnectionRequests").GetProperty("limit").GetInt64());
        Assert.Equal(JsonValueKind.Null, Feature(pro, "ActiveStudyPlans").GetProperty("limit").ValueKind);
    }

    [Fact]
    public async Task A_new_user_is_on_the_free_tier()
    {
        var user = await api.CreateUserAsync();

        var tier = await CurrentTier(user);

        Assert.Equal("Free", tier.GetProperty("id").GetString());
        Assert.Equal(JsonValueKind.Null, tier.GetProperty("source").ValueKind);
        var requests = Feature(tier.GetProperty("features"), "DailyConnectionRequests");
        Assert.Equal(10, requests.GetProperty("limit").GetInt64());
        Assert.Equal(0, requests.GetProperty("used").GetInt64());
    }

    [Fact]
    public async Task An_admin_grant_moves_the_user_to_pro_and_is_audited()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        var endsAt = DateTimeOffset.UtcNow.AddDays(30);

        var response = await admin.Client.PostAsJsonAsync($"/admin/users/{user.Id}/service-tier-grants", new { serviceTier = "Pro", endsAt, note = "Beta tester" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tier = await CurrentTier(user);
        Assert.Equal("Pro", tier.GetProperty("id").GetString());
        Assert.Equal("Admin", tier.GetProperty("source").GetString());
        Assert.Equal(endsAt.ToUnixTimeSeconds(), tier.GetProperty("endsAt").GetDateTimeOffset().ToUnixTimeSeconds());
        var action = await api.UseDbAsync(db => db.AdminActions.SingleAsync(x => x.TargetUserId == user.Id && x.Type == AdminActionTypeEnum.GrantServiceTier));
        Assert.Equal(admin.Id, action.AdminUserId);
    }

    [Fact]
    public async Task An_expired_grant_puts_the_user_back_on_free()
    {
        var user = await api.CreateUserAsync();
        await api.UseDbAsync(async db =>
        {
            db.ServiceTierGrants.Add(new ServiceTierGrant
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                ServiceTierId = ServiceTierEnum.Pro,
                Source = ServiceTierGrantSourceEnum.Admin,
                StartsAt = DateTimeOffset.UtcNow.AddDays(-30),
                EndsAt = DateTimeOffset.UtcNow.AddMinutes(-1),
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-30)
            });
            await db.SaveChangesAsync();
        });

        Assert.Equal("Free", (await CurrentTier(user)).GetProperty("id").GetString());
    }

    [Fact]
    public async Task Revoking_a_grant_puts_the_user_back_on_free_and_cannot_be_repeated()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        var grant = await Json(await admin.Client.PostAsJsonAsync($"/admin/users/{user.Id}/service-tier-grants", new { serviceTier = "Pro" }));
        var grantId = grant.GetProperty("id").GetGuid();

        var revoked = await admin.Client.PostAsJsonAsync($"/admin/users/{user.Id}/service-tier-grants/{grantId}/revoke", new { note = "Ended test" });
        var again = await admin.Client.PostAsync($"/admin/users/{user.Id}/service-tier-grants/{grantId}/revoke", null);

        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("Free", (await CurrentTier(user)).GetProperty("id").GetString());
        Assert.Equal(1, await api.UseDbAsync(db => db.AdminActions.CountAsync(x => x.TargetUserId == user.Id && x.Type == AdminActionTypeEnum.RevokeServiceTier)));
        var grants = (await Json(await admin.Client.GetAsync($"/admin/users/{user.Id}/service-tier-grants"))).EnumerateArray().ToList();
        var listed = Assert.Single(grants);
        Assert.False(listed.GetProperty("isActive").GetBoolean());
        Assert.Equal(admin.Id, listed.GetProperty("revokedByUser").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Invalid_grants_are_rejected()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();

        var free = await admin.Client.PostAsJsonAsync($"/admin/users/{user.Id}/service-tier-grants", new { serviceTier = "Free" });
        var past = await admin.Client.PostAsJsonAsync($"/admin/users/{user.Id}/service-tier-grants", new { serviceTier = "Pro", endsAt = DateTimeOffset.UtcNow.AddDays(-1) });
        var missing = await admin.Client.PostAsJsonAsync($"/admin/users/{Guid.NewGuid()}/service-tier-grants", new { serviceTier = "Pro" });
        var notAdmin = await user.Client.PostAsJsonAsync($"/admin/users/{user.Id}/service-tier-grants", new { serviceTier = "Pro" });

        Assert.Equal(HttpStatusCode.BadRequest, free.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, past.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, notAdmin.StatusCode);
    }

    [Fact]
    public async Task A_free_user_cannot_send_more_than_10_connection_requests_a_day()
    {
        var user = await api.CreateUserAsync();
        var target = await api.CreateUserAsync();
        await Seed.FeatureUsagesAsync(api, user, FeatureEnum.DailyConnectionRequests, 10, DateTimeOffset.UtcNow.AddHours(-2));

        var response = await user.Client.PostAsync($"/users/{target.Id}/connection-requests", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await Json(response);
        Assert.Equal("ServiceTierLimitReached", problem.GetProperty("errorCode").GetString());
        Assert.Equal("DailyConnectionRequests", problem.GetProperty("feature").GetString());
        Assert.Equal(10, problem.GetProperty("limit").GetInt64());
        var resetsAt = problem.GetProperty("resetsAt").GetDateTimeOffset();
        Assert.InRange(resetsAt, DateTimeOffset.UtcNow.AddHours(21), DateTimeOffset.UtcNow.AddHours(23));
    }

    [Fact]
    public async Task Requests_older_than_24_hours_do_not_count()
    {
        var user = await api.CreateUserAsync();
        var target = await api.CreateUserAsync();
        await Seed.FeatureUsagesAsync(api, user, FeatureEnum.DailyConnectionRequests, 10, DateTimeOffset.UtcNow.AddHours(-25));

        var response = await user.Client.PostAsync($"/users/{target.Id}/connection-requests", null);

        Assert.True(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task A_pro_user_can_send_more_than_10_connection_requests_a_day()
    {
        var user = await api.CreateUserAsync();
        var target = await api.CreateUserAsync();
        await Seed.ProAsync(api, user);
        await Seed.FeatureUsagesAsync(api, user, FeatureEnum.DailyConnectionRequests, 10, DateTimeOffset.UtcNow.AddHours(-2));

        var response = await user.Client.PostAsync($"/users/{target.Id}/connection-requests", null);

        Assert.True(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task A_sent_request_is_counted_and_shown_in_the_users_usage()
    {
        var user = await api.CreateUserAsync();
        var target = await api.CreateUserAsync();

        await user.Client.PostAsync($"/users/{target.Id}/connection-requests", null);

        var requests = Feature((await CurrentTier(user)).GetProperty("features"), "DailyConnectionRequests");
        Assert.Equal(1, requests.GetProperty("used").GetInt64());
        Assert.NotEqual(JsonValueKind.Null, requests.GetProperty("resetsAt").ValueKind);
    }

    [Fact]
    public async Task A_failed_request_does_not_use_up_the_quota()
    {
        var user = await api.CreateUserAsync();

        var response = await user.Client.PostAsync($"/users/{Guid.NewGuid()}/connection-requests", null);

        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(0, await api.UseDbAsync(db => db.FeatureUsages.CountAsync(x => x.UserId == user.Id)));
    }

    [Fact]
    public async Task Requests_sent_at_the_same_moment_never_go_over_the_limit()
    {
        var user = await api.CreateUserAsync();
        var targets = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => api.CreateUserAsync()));
        await Seed.FeatureUsagesAsync(api, user, FeatureEnum.DailyConnectionRequests, 9, DateTimeOffset.UtcNow.AddHours(-1));

        var responses = await Task.WhenAll(targets.Select(x => user.Client.PostAsync($"/users/{x.Id}/connection-requests", null)));

        Assert.Equal(1, responses.Count(x => x.IsSuccessStatusCode));
        Assert.Equal(4, responses.Count(x => x.StatusCode == HttpStatusCode.Forbidden));
        Assert.Equal(10, await api.UseDbAsync(db => db.FeatureUsages.CountAsync(x => x.UserId == user.Id)));
    }

    [Fact]
    public async Task An_admin_limit_change_applies_at_once_and_is_audited()
    {
        var admin = await api.CreateAdminAsync();
        var user = await api.CreateUserAsync();
        var target = await api.CreateUserAsync();
        await Seed.FeatureUsagesAsync(api, user, FeatureEnum.DailyConnectionRequests, 1, DateTimeOffset.UtcNow.AddHours(-1));

        try
        {
            var updated = await admin.Client.PutAsJsonAsync("/admin/service-tiers/Free/limits/DailyConnectionRequests", new { isEnabled = true, limit = 1 });

            Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
            Assert.Equal(admin.Id, (await Json(updated)).GetProperty("updatedByUser").GetProperty("id").GetGuid());
            Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsync($"/users/{target.Id}/connection-requests", null)).StatusCode);
            var action = await api.UseDbAsync(db => db.AdminActions
                .Where(x => x.AdminUserId == admin.Id && x.Type == AdminActionTypeEnum.UpdateServiceTierLimit)
                .SingleAsync());
            Assert.Null(action.TargetUserId);
            Assert.Equal("Free DailyConnectionRequests: 10 -> 1", action.Note);
        }
        finally
        {
            await admin.Client.PutAsJsonAsync("/admin/service-tiers/Free/limits/DailyConnectionRequests", new { isEnabled = true, limit = 10 });
        }
    }

    [Fact]
    public async Task Invalid_limit_changes_are_rejected()
    {
        var admin = await api.CreateAdminAsync();

        var toggleWithLimit = await admin.Client.PutAsJsonAsync("/admin/service-tiers/Pro/limits/CrossUniversityDiscovery", new { isEnabled = true, limit = 5 });
        var negative = await admin.Client.PutAsJsonAsync("/admin/service-tiers/Free/limits/DailyConnectionRequests", new { isEnabled = true, limit = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, toggleWithLimit.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, negative.StatusCode);
        Assert.Equal(10, await api.UseDbAsync(db => db.ServiceTierLimits
            .Where(x => x.ServiceTierId == ServiceTierEnum.Free && x.FeatureId == FeatureEnum.DailyConnectionRequests)
            .Select(x => x.Limit)
            .SingleAsync()));
    }

    [Fact]
    public async Task A_free_user_cannot_upload_a_file_over_10_mb()
    {
        var user = await api.CreateUserAsync();

        var tooLarge = await user.Client.PostAsJsonAsync("/files", new { fileName = "a.jpg", contentType = "image/jpeg", sizeBytes = 10L * 1024 * 1024 + 1 });
        var atLimit = await user.Client.PostAsJsonAsync("/files", new { fileName = "a.jpg", contentType = "image/jpeg", sizeBytes = 10L * 1024 * 1024 });

        Assert.Equal(HttpStatusCode.Forbidden, tooLarge.StatusCode);
        var problem = await Json(tooLarge);
        Assert.Equal("UploadMaxSize", problem.GetProperty("feature").GetString());
        Assert.Equal(10L * 1024 * 1024, problem.GetProperty("limit").GetInt64());
        Assert.Equal(HttpStatusCode.OK, atLimit.StatusCode);
    }

    [Fact]
    public async Task A_pro_user_can_upload_a_file_over_10_mb()
    {
        var user = await api.CreateUserAsync();
        await Seed.ProAsync(api, user);

        var response = await user.Client.PostAsJsonAsync("/files", new { fileName = "a.jpg", contentType = "image/jpeg", sizeBytes = 12L * 1024 * 1024 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_free_user_cannot_discover_across_universities_but_a_pro_user_can()
    {
        var free = await api.CreateUserAsync();
        var pro = await api.CreateUserAsync();
        await Seed.ProAsync(api, pro);

        var freeResponse = await free.Client.GetAsync("/users/all-universities");
        var proResponse = await pro.Client.GetAsync("/users/all-universities");

        Assert.Equal(HttpStatusCode.Forbidden, freeResponse.StatusCode);
        Assert.Equal("CrossUniversityDiscovery", (await Json(freeResponse)).GetProperty("feature").GetString());
        Assert.Equal(HttpStatusCode.OK, proResponse.StatusCode);
    }

    [Fact]
    public async Task Discovery_shows_the_own_and_nearby_universities_and_all_of_them_for_pro()
    {
        var field = await Seed.FieldOfStudyAsync(api);
        var (home, _) = await Seed.UniversityAsync(api, new NetTopologySuite.Geometries.Point(10.0, 50.0) { SRID = 4326 });
        var (nearby, _) = await Seed.UniversityAsync(api, new NetTopologySuite.Geometries.Point(10.02, 50.0) { SRID = 4326 });
        var (far, _) = await Seed.UniversityAsync(api, new NetTopologySuite.Geometries.Point(12.0, 50.0) { SRID = 4326 });
        var viewer = await api.CreateUserAsync("Viewer");
        var classmate = await api.CreateUserAsync("Classmate");
        var neighbour = await api.CreateUserAsync("Neighbour");
        var stranger = await api.CreateUserAsync("Stranger");
        await Seed.EnrollmentAsync(api, viewer, home, field);
        await Seed.EnrollmentAsync(api, classmate, home, field);
        await Seed.EnrollmentAsync(api, neighbour, nearby, field);
        await Seed.EnrollmentAsync(api, stranger, far, field);

        var nearbyIds = await DiscoveredIds(viewer, $"/users?fieldOfStudyId={field.Id}");
        await Seed.ProAsync(api, viewer);
        var allIds = await DiscoveredIds(viewer, $"/users/all-universities?fieldOfStudyId={field.Id}");

        Assert.Equal(new[] { classmate.Id, neighbour.Id }.Order(), nearbyIds.Order());
        Assert.Equal(new[] { classmate.Id, neighbour.Id, stranger.Id }.Order(), allIds.Order());
    }

    [Fact]
    public async Task Discovery_is_empty_for_a_user_without_an_enrollment()
    {
        var viewer = await api.CreateUserAsync();

        var page = await Json(await viewer.Client.GetAsync("/users"));

        Assert.Empty(page.GetProperty("items").EnumerateArray());
    }

    private static async Task<List<Guid>> DiscoveredIds(TestUser viewer, string url)
    {
        var page = await Json(await viewer.Client.GetAsync(url));

        return page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToList();
    }
}
