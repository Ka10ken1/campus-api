using System.Net;
using CampusApi.Data.Entities.Notifications;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Devices;

[Collection(ApiCollection.Name)]
public class DeviceTests(ApiFixture api)
{
    private static string NewToken() => $"fcm-{Guid.NewGuid():N}{Guid.NewGuid():N}";

    private static string NewInstallationId() => Guid.NewGuid().ToString("N");

    private static Task<HttpResponseMessage> Register(TestUser user, string token, string installationId, string platform = "Android") =>
        user.Client.PutAsJsonAsync("/devices", new { token, installationId, platform });

    private Task<List<DeviceToken>> DevicesWithToken(string token) =>
        api.UseDbAsync(db => db.DeviceTokens.Where(x => x.Token == token).ToListAsync());

    [Fact]
    public async Task Registering_a_new_device_stores_it_for_the_user()
    {
        var user = await api.CreateUserAsync();
        var token = NewToken();
        var installationId = NewInstallationId();

        var response = await Register(user, token, installationId, "Ios");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var device = Assert.Single(await DevicesWithToken(token));
        Assert.Equal(user.Id, device.UserId);
        Assert.Equal(installationId, device.InstallationId);
        Assert.Equal(CampusApi.Data.Enums.Notifications.DevicePlatformEnum.Ios, device.Platform);
    }

    [Fact]
    public async Task Registering_the_same_device_again_does_not_add_a_second_row()
    {
        var user = await api.CreateUserAsync();
        var token = NewToken();
        var installationId = NewInstallationId();

        await Register(user, token, installationId);
        var response = await Register(user, token, installationId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Single(await DevicesWithToken(token));
    }

    [Fact]
    public async Task A_refreshed_token_replaces_the_old_one_for_the_same_installation()
    {
        var user = await api.CreateUserAsync();
        var installationId = NewInstallationId();
        var oldToken = NewToken();
        var newToken = NewToken();
        await Register(user, oldToken, installationId);

        var response = await Register(user, newToken, installationId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await DevicesWithToken(oldToken));
        Assert.Single(await DevicesWithToken(newToken));
    }

    [Fact]
    public async Task Signing_in_as_someone_else_on_the_same_installation_moves_the_device()
    {
        var first = await api.CreateUserAsync();
        var second = await api.CreateUserAsync();
        var token = NewToken();
        var installationId = NewInstallationId();
        await Register(first, token, installationId);

        var response = await Register(second, token, installationId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(second.Id, Assert.Single(await DevicesWithToken(token)).UserId);
    }

    [Fact]
    public async Task Knowing_someone_elses_installation_id_is_not_enough_to_take_it_over()
    {
        var owner = await api.CreateUserAsync();
        var attacker = await api.CreateUserAsync();
        var ownerToken = NewToken();
        var attackerToken = NewToken();
        var installationId = NewInstallationId();
        await Register(owner, ownerToken, installationId);

        var response = await Register(attacker, attackerToken, installationId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(owner.Id, Assert.Single(await DevicesWithToken(ownerToken)).UserId);
        Assert.Empty(await DevicesWithToken(attackerToken));
    }

    [Fact]
    public async Task Knowing_someone_elses_token_is_not_enough_to_take_it_over()
    {
        var owner = await api.CreateUserAsync();
        var attacker = await api.CreateUserAsync();
        var token = NewToken();
        await Register(owner, token, NewInstallationId());

        var response = await Register(attacker, token, NewInstallationId());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(owner.Id, Assert.Single(await DevicesWithToken(token)).UserId);
    }

    [Fact]
    public async Task A_device_registered_before_installation_ids_can_be_claimed_by_its_token()
    {
        var user = await api.CreateUserAsync();
        var token = NewToken();
        await api.UseDbAsync(async db =>
        {
            db.DeviceTokens.Add(new DeviceToken { Id = Guid.NewGuid(), UserId = (await db.Users.FirstAsync()).Id, Token = token });
            await db.SaveChangesAsync();
        });
        var installationId = NewInstallationId();

        var response = await Register(user, token, installationId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var device = Assert.Single(await DevicesWithToken(token));
        Assert.Equal(user.Id, device.UserId);
        Assert.Equal(installationId, device.InstallationId);
    }

    [Theory]
    [InlineData("", "0123456789abcdef0123456789abcdef")]
    [InlineData("token", "short")]
    [InlineData("token", "not valid because of spaces and !!! characters")]
    public async Task Invalid_tokens_and_installation_ids_are_rejected(string token, string installationId)
    {
        var user = await api.CreateUserAsync();

        var response = await Register(user, token, installationId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_platform_is_rejected()
    {
        var user = await api.CreateUserAsync();

        var response = await Register(user, NewToken(), NewInstallationId(), "Symbian");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unregistering_removes_the_users_own_device()
    {
        var user = await api.CreateUserAsync();
        var token = NewToken();
        await Register(user, token, NewInstallationId());

        var response = await user.Client.PostAsJsonAsync("/devices/unregister", new { token });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await DevicesWithToken(token));
    }

    [Fact]
    public async Task Unregistering_does_not_remove_someone_elses_device()
    {
        var owner = await api.CreateUserAsync();
        var other = await api.CreateUserAsync();
        var token = NewToken();
        await Register(owner, token, NewInstallationId());

        await other.Client.PostAsJsonAsync("/devices/unregister", new { token });

        Assert.Single(await DevicesWithToken(token));
    }

    [Fact]
    public async Task Registering_without_signing_in_is_unauthorized()
    {
        var response = await api.CreateAnonymousClient().PutAsJsonAsync("/devices", new { token = NewToken(), installationId = NewInstallationId(), platform = "Android" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
