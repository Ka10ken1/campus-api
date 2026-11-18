using System.Net;
using System.Text.Json;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.UniversityEmails;

[Collection(ApiCollection.Name)]
public class UniversityEmailTests(ApiFixture api)
{
    private async Task<(TestUser User, string Email)> StudentAsync()
    {
        var (_, domain) = await Seed.UniversityAsync(api);

        return (await api.CreateUserAsync(), $"student{Guid.NewGuid():N}@{domain}");
    }

    private static Task<HttpResponseMessage> Add(TestUser user, string email) =>
        user.Client.PostAsJsonAsync("/university-emails", new { email });

    private async Task<JsonElement> SentVerification(string email)
    {
        var events = await api.OutboxMessagesAsync("UniversityEmailVerificationRequestedMessage", email);

        return Assert.Single(events).Message();
    }

    [Fact]
    public async Task Adding_a_university_email_queues_one_verification_email_with_a_six_digit_code()
    {
        var (user, email) = await StudentAsync();

        var response = await Add(user, email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sent = await SentVerification(email);
        Assert.Equal(email, sent.GetProperty("email").GetString());
        Assert.Matches("^[0-9]{6}$", sent.GetProperty("code").GetString()!);
        var codeExpiresAt = sent.GetProperty("codeExpiresAt").GetDateTimeOffset();
        Assert.InRange(codeExpiresAt - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));
    }

    [Fact]
    public async Task The_code_in_the_queued_email_verifies_the_address()
    {
        var (user, email) = await StudentAsync();
        var added = await (await Add(user, email)).Content.ReadFromJsonAsync<JsonElement>();
        var code = (await SentVerification(email)).GetProperty("code").GetString();

        var response = await user.Client.PostAsJsonAsync("/university-emails/verify", new { universityEmailId = added.GetProperty("id").GetGuid(), code });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isVerified").GetBoolean());
    }

    [Fact]
    public async Task A_wrong_code_does_not_verify_the_address()
    {
        var (user, email) = await StudentAsync();
        var added = await (await Add(user, email)).Content.ReadFromJsonAsync<JsonElement>();
        var code = (await SentVerification(email)).GetProperty("code").GetString();
        var wrong = code == "000000" ? "000001" : "000000";

        var response = await user.Client.PostAsJsonAsync("/university-emails/verify", new { universityEmailId = added.GetProperty("id").GetGuid(), code = wrong });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Asking_again_straight_away_is_rate_limited_and_queues_no_second_email()
    {
        var (user, email) = await StudentAsync();
        await Add(user, email);

        var response = await Add(user, email);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        await SentVerification(email);
    }

    [Fact]
    public async Task Requests_at_the_same_moment_queue_only_one_email()
    {
        var (user, email) = await StudentAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Add(user, email)));

        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.OK);
        Assert.All(responses.Where(x => x.StatusCode != HttpStatusCode.OK), x => Assert.Equal(HttpStatusCode.TooManyRequests, x.StatusCode));
        await SentVerification(email);
    }

    [Fact]
    public async Task A_failed_request_queues_no_email()
    {
        var user = await api.CreateUserAsync();
        var email = $"student{Guid.NewGuid():N}@unknown-university.example";

        var response = await Add(user, email);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await api.OutboxMessagesAsync("UniversityEmailVerificationRequestedMessage", email));
    }

    [Fact]
    public async Task An_address_that_is_not_an_email_is_rejected()
    {
        var user = await api.CreateUserAsync();

        var response = await Add(user, "not-an-email");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_address_already_verified_by_someone_else_is_a_conflict()
    {
        var (owner, email) = await StudentAsync();
        var added = await (await Add(owner, email)).Content.ReadFromJsonAsync<JsonElement>();
        var code = (await SentVerification(email)).GetProperty("code").GetString();
        await owner.Client.PostAsJsonAsync("/university-emails/verify", new { universityEmailId = added.GetProperty("id").GetGuid(), code });
        var other = await api.CreateUserAsync();

        var response = await Add(other, email);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
