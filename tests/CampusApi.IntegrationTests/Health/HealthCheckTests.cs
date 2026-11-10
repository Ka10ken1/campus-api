using System.Net;
using CampusApi.IntegrationTests.Infrastructure;

namespace CampusApi.IntegrationTests.Health;

[Collection(ApiCollection.Name)]
public class HealthCheckTests(ApiFixture api)
{
    [Fact]
    public async Task Live_says_the_process_is_up_without_signing_in()
    {
        var response = await api.CreateAnonymousClient().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Ready_is_unhealthy_while_the_message_broker_is_unreachable()
    {
        var response = await api.CreateAnonymousClient().GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task The_health_endpoints_are_not_rate_limited()
    {
        var client = api.CreateAnonymousClient();

        var responses = await Task.WhenAll(Enumerable.Range(0, 150).Select(_ => client.GetAsync("/health/live")));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
    }
}
