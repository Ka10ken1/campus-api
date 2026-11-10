using System.Net;
using CampusApi.IntegrationTests.Infrastructure;

namespace CampusApi.IntegrationTests.Auth;

[Collection(ApiCollection.Name)]
public class AuthenticationTests(ApiFixture api)
{
    [Theory]
    [InlineData("/conversations")]
    [InlineData("/connections")]
    [InlineData("/university-emails")]
    [InlineData("/users/me/blocked")]
    public async Task Protected_endpoints_reject_requests_without_a_token(string path)
    {
        var response = await api.CreateAnonymousClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_that_was_not_issued_by_the_api_is_rejected()
    {
        var client = api.CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjMifQ.invalid");

        var response = await client.GetAsync("/conversations");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_signed_in_user_can_reach_protected_endpoints()
    {
        var user = await api.CreateUserAsync();

        var response = await user.Client.GetAsync("/conversations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Responses_carry_the_security_headers()
    {
        var response = await api.CreateAnonymousClient().GetAsync("/conversations");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
    }
}
