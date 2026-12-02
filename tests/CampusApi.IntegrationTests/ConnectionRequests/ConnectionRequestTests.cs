using System.Net;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums.Connections;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.ConnectionRequests;

[Collection(ApiCollection.Name)]
public class ConnectionRequestTests(ApiFixture api)
{
    private static Task<HttpResponseMessage> Send(TestUser from, TestUser to) =>
        from.Client.PostAsync($"/users/{to.Id}/connection-requests", null);

    private Task<List<ConnectionRequest>> RequestsBetween(TestUser first, TestUser second) =>
        api.UseDbAsync(db => db.ConnectionRequests
            .Where(x => (x.RequesterUserId == first.Id && x.ReceiverUserId == second.Id) || (x.RequesterUserId == second.Id && x.ReceiverUserId == first.Id))
            .ToListAsync());

    private async Task<Guid> SendAndGetId(TestUser from, TestUser to)
    {
        var response = await Send(from, to);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<Guid>();
    }

    [Fact]
    public async Task Sending_a_request_creates_a_pending_request()
    {
        var ana = await api.CreateUserAsync("Ana");
        var bea = await api.CreateUserAsync("Bea");

        var response = await Send(ana, bea);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var request = Assert.Single(await RequestsBetween(ana, bea));
        Assert.Equal(ana.Id, request.RequesterUserId);
        Assert.Equal(ConnectionRequestStatusEnum.Pending, request.Status);
    }

    [Fact]
    public async Task Sending_the_same_request_twice_is_a_conflict()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        await SendAndGetId(ana, bea);

        var response = await Send(ana, bea);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Single(await RequestsBetween(ana, bea));
    }

    [Fact]
    public async Task Requesting_someone_who_already_requested_you_is_a_conflict()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        await SendAndGetId(ana, bea);

        var response = await Send(bea, ana);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Single(await RequestsBetween(ana, bea));
    }

    [Fact]
    public async Task Two_people_requesting_each_other_at_the_same_moment_end_up_with_one_request()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var ana = await api.CreateUserAsync();
            var bea = await api.CreateUserAsync();

            var responses = await Task.WhenAll(Send(ana, bea), Send(bea, ana));

            Assert.Single(responses, x => x.StatusCode == HttpStatusCode.OK);
            Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Conflict);
            Assert.Single(await RequestsBetween(ana, bea));
        }
    }

    [Fact]
    public async Task You_cannot_request_yourself()
    {
        var ana = await api.CreateUserAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await Send(ana, ana)).StatusCode);
    }

    [Fact]
    public async Task Requesting_a_user_that_does_not_exist_is_not_found()
    {
        var ana = await api.CreateUserAsync();

        var response = await ana.Client.PostAsync($"/users/{Guid.NewGuid()}/connection-requests", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Blocked_users_cannot_send_requests_to_each_other()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        await ana.Client.PostAsync($"/users/{bea.Id}/block", null);

        Assert.Equal(HttpStatusCode.Forbidden, (await Send(bea, ana)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(ana, bea)).StatusCode);
    }

    [Fact]
    public async Task The_receiver_can_accept_a_request()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await SendAndGetId(ana, bea);

        var response = await bea.Client.PostAsync($"/connection-requests/{requestId}/accept", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(ConnectionRequestStatusEnum.Accepted, Assert.Single(await RequestsBetween(ana, bea)).Status);
    }

    [Fact]
    public async Task Only_the_receiver_can_accept_a_request()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await SendAndGetId(ana, bea);

        var response = await ana.Client.PostAsync($"/connection-requests/{requestId}/accept", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ConnectionRequestStatusEnum.Pending, Assert.Single(await RequestsBetween(ana, bea)).Status);
    }

    [Fact]
    public async Task A_declined_request_cannot_be_sent_again_straight_away()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await SendAndGetId(ana, bea);
        await bea.Client.PostAsync($"/connection-requests/{requestId}/decline", null);

        var response = await Send(ana, bea);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A_declined_request_can_be_sent_again_after_the_cooldown()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await SendAndGetId(ana, bea);
        await bea.Client.PostAsync($"/connection-requests/{requestId}/decline", null);
        await api.UseDbAsync(db => db.ConnectionRequests
            .Where(x => x.Id == requestId)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.RespondedAt, DateTimeOffset.UtcNow.AddDays(-8))));

        var response = await Send(ana, bea);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var request = Assert.Single(await RequestsBetween(ana, bea));
        Assert.Equal(ConnectionRequestStatusEnum.Pending, request.Status);
    }

    [Fact]
    public async Task The_receiver_can_undo_a_decline()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await SendAndGetId(ana, bea);
        await bea.Client.PostAsync($"/connection-requests/{requestId}/decline", null);

        var response = await bea.Client.PostAsync($"/connection-requests/{requestId}/restore", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var request = Assert.Single(await RequestsBetween(ana, bea));
        Assert.Equal(ConnectionRequestStatusEnum.Pending, request.Status);
        Assert.Null(request.RespondedAt);
    }

    [Fact]
    public async Task Only_the_receiver_can_undo_a_decline()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await SendAndGetId(ana, bea);
        await bea.Client.PostAsync($"/connection-requests/{requestId}/decline", null);

        var response = await ana.Client.PostAsync($"/connection-requests/{requestId}/restore", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_request_that_was_not_declined_cannot_be_restored()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await SendAndGetId(ana, bea);

        var response = await bea.Client.PostAsync($"/connection-requests/{requestId}/restore", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A_cancelled_request_can_be_sent_again_immediately()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await SendAndGetId(ana, bea);
        await ana.Client.DeleteAsync($"/connection-requests/{requestId}");

        var response = await Send(ana, bea);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(await RequestsBetween(ana, bea));
    }

    [Fact]
    public async Task Removing_a_connection_lets_them_connect_again()
    {
        var ana = await api.CreateUserAsync();
        var bea = await api.CreateUserAsync();
        var requestId = await SendAndGetId(ana, bea);
        await bea.Client.PostAsync($"/connection-requests/{requestId}/accept", null);

        var removed = await ana.Client.DeleteAsync($"/connections/{bea.Id}");

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Empty(await RequestsBetween(ana, bea));
        Assert.Equal(HttpStatusCode.OK, (await Send(bea, ana)).StatusCode);
    }
}
