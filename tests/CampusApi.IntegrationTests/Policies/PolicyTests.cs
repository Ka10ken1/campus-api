using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.Policies;
using CampusApi.Data.Enums;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Policies;

[Collection(ApiCollection.Name)]
public class PolicyTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static List<Guid> PendingIds(JsonElement userInfo) =>
        userInfo.GetProperty("pendingPolicies").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToList();

    private async Task<List<Guid>> CurrentPolicyIdsAsync() =>
        (await Json(await api.CreateAnonymousClient().GetAsync("/policies")))
            .EnumerateArray()
            .Select(x => x.GetProperty("id").GetGuid())
            .ToList();

    [Fact]
    public async Task Anyone_can_list_the_current_policies()
    {
        var policies = await Json(await api.CreateAnonymousClient().GetAsync("/policies"));

        var slugs = policies.EnumerateArray().Select(x => x.GetProperty("slug").GetString()).ToList();
        Assert.Equal(["privacy-policy", "terms-of-service"], slugs);
    }

    [Theory]
    [InlineData("privacy-policy", "Privacy Policy")]
    [InlineData("terms-of-service", "Terms of Service")]
    public async Task Each_policy_has_a_public_web_page(string slug, string title)
    {
        var response = await api.CreateAnonymousClient().GetAsync($"/policies/{slug}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains($"<h1>{title}</h1>", await response.Content.ReadAsStringAsync());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task An_unknown_policy_page_is_not_found()
    {
        var response = await api.CreateAnonymousClient().GetAsync("/policies/cookie-policy");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_new_user_must_accept_every_current_policy()
    {
        var user = await api.CreateUserAsync();

        var userInfo = await Json(await user.Client.GetAsync("/userInfo"));

        Assert.Equal((await CurrentPolicyIdsAsync()).Order(), PendingIds(userInfo).Order());
    }

    [Fact]
    public async Task Accepting_the_policies_clears_them_and_can_be_repeated()
    {
        var user = await api.CreateUserAsync();
        var policyIds = await CurrentPolicyIdsAsync();

        var accepted = await Json(await user.Client.PostAsJsonAsync("/policies/accept", new { policyIds }));
        var again = await Json(await user.Client.PostAsJsonAsync("/policies/accept", new { policyIds }));

        Assert.Empty(PendingIds(accepted));
        Assert.Empty(PendingIds(again));
        Assert.Equal(policyIds.Count, await api.UseDbAsync(db => db.AcceptedPolicies.CountAsync(x => x.UserId == user.Id)));
    }

    [Fact]
    public async Task Accepting_requires_at_least_one_policy()
    {
        var user = await api.CreateUserAsync();

        var response = await user.Client.PostAsJsonAsync("/policies/accept", new { policyIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Accepting_policies_requires_signing_in()
    {
        var response = await api.CreateAnonymousClient().PostAsJsonAsync("/policies/accept", new { policyIds = await CurrentPolicyIdsAsync() });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_new_version_asks_users_to_accept_again_and_the_old_one_can_no_longer_be_accepted()
    {
        var user = await api.CreateUserAsync();
        var policyIds = await CurrentPolicyIdsAsync();
        await Json(await user.Client.PostAsJsonAsync("/policies/accept", new { policyIds }));
        var oldPrivacy = await api.UseDbAsync(db => db.Policies.AsNoTracking().SingleAsync(x => policyIds.Contains(x.Id) && x.Type == PolicyType.PrivacyPolicy));
        var newer = new Policy { Id = Guid.NewGuid(), Type = PolicyType.PrivacyPolicy, Version = oldPrivacy.Version + 1, Content = "<p>Updated</p>", PublishedAt = DateTimeOffset.UtcNow.AddMinutes(-1) };
        await api.UseDbAsync(async db =>
        {
            db.Policies.Add(newer);
            await db.SaveChangesAsync();
        });

        try
        {
            var userInfo = await Json(await user.Client.GetAsync("/userInfo"));
            var stale = await user.Client.PostAsJsonAsync("/policies/accept", new { policyIds = new[] { oldPrivacy.Id } });

            Assert.Equal([newer.Id], PendingIds(userInfo));
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        }
        finally
        {
            await api.UseDbAsync(async db =>
            {
                await db.AcceptedPolicies.Where(x => x.PolicyId == newer.Id).ExecuteDeleteAsync();
                await db.Policies.Where(x => x.Id == newer.Id).ExecuteDeleteAsync();
            });
        }
    }

    [Fact]
    public async Task A_version_published_for_a_future_date_does_not_apply_yet()
    {
        var user = await api.CreateUserAsync();
        var policyIds = await CurrentPolicyIdsAsync();
        await Json(await user.Client.PostAsJsonAsync("/policies/accept", new { policyIds }));
        var scheduled = new Policy { Id = Guid.NewGuid(), Type = PolicyType.TermsOfService, Version = 100, Content = "<p>Later</p>", PublishedAt = DateTimeOffset.UtcNow.AddDays(7) };
        await api.UseDbAsync(async db =>
        {
            db.Policies.Add(scheduled);
            await db.SaveChangesAsync();
        });

        try
        {
            var userInfo = await Json(await user.Client.GetAsync("/userInfo"));

            Assert.Empty(PendingIds(userInfo));
            Assert.DoesNotContain(scheduled.Id, await CurrentPolicyIdsAsync());
        }
        finally
        {
            await api.UseDbAsync(db => db.Policies.Where(x => x.Id == scheduled.Id).ExecuteDeleteAsync());
        }
    }
}
