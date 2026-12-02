using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Enums.Moderation;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Reports;

[Collection(ApiCollection.Name)]
public class ReportTests(ApiFixture api)
{
    private Task<List<UserReport>> ReportsBy(TestUser reporter) =>
        api.UseDbAsync(db => db.UserReports.Where(x => x.ReporterUserId == reporter.Id).ToListAsync());

    private async Task<(Guid ConversationId, Guid MessageId)> MessageFromAsync(TestUser sender, TestUser recipient, string body)
    {
        var conversation = await (await sender.Client.PostAsJsonAsync("/conversations", new { userId = recipient.Id })).Content.ReadFromJsonAsync<JsonElement>();
        var conversationId = conversation.GetProperty("id").GetGuid();
        var message = await (await sender.Client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body })).Content.ReadFromJsonAsync<JsonElement>();

        return (conversationId, message.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Reporting_a_user_stores_an_open_report()
    {
        var reporter = await api.CreateUserAsync();
        var reported = await api.CreateUserAsync();

        var response = await reporter.Client.PostAsJsonAsync("/reports", new { userId = reported.Id, reason = "Harassment", details = "  Keeps messaging me  " });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var report = Assert.Single(await ReportsBy(reporter));
        Assert.Equal(reported.Id, report.ReportedUserId);
        Assert.Equal(UserReportReasonEnum.Harassment, report.Reason);
        Assert.Equal("Keeps messaging me", report.Details);
        Assert.Equal(UserReportStatusEnum.Open, report.Status);
        Assert.Null(report.MessageId);
    }

    [Fact]
    public async Task Reporting_a_message_keeps_a_copy_of_its_text_and_reports_its_sender()
    {
        var sender = await api.CreateUserAsync();
        var reporter = await api.CreateUserAsync();
        var (_, messageId) = await MessageFromAsync(sender, reporter, "You are useless");

        var response = await reporter.Client.PostAsJsonAsync("/reports", new { messageId, reason = "Harassment" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var report = Assert.Single(await ReportsBy(reporter));
        Assert.Equal(sender.Id, report.ReportedUserId);
        Assert.Equal(messageId, report.MessageId);
        Assert.Equal("You are useless", report.MessageBody);
    }

    [Fact]
    public async Task Someone_outside_the_conversation_cannot_report_its_messages()
    {
        var sender = await api.CreateUserAsync();
        var recipient = await api.CreateUserAsync();
        var outsider = await api.CreateUserAsync();
        var (_, messageId) = await MessageFromAsync(sender, recipient, "Private");

        var response = await outsider.Client.PostAsJsonAsync("/reports", new { messageId, reason = "Spam" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await ReportsBy(outsider));
    }

    [Fact]
    public async Task You_cannot_report_yourself()
    {
        var user = await api.CreateUserAsync();

        var response = await user.Client.PostAsJsonAsync("/reports", new { userId = user.Id, reason = "Spam" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task You_cannot_report_your_own_message()
    {
        var sender = await api.CreateUserAsync();
        var recipient = await api.CreateUserAsync();
        var (_, messageId) = await MessageFromAsync(sender, recipient, "Hi");

        var response = await sender.Client.PostAsJsonAsync("/reports", new { messageId, reason = "Spam" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Reporting_a_user_that_does_not_exist_is_not_found()
    {
        var reporter = await api.CreateUserAsync();

        var response = await reporter.Client.PostAsJsonAsync("/reports", new { userId = Guid.NewGuid(), reason = "Spam" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_report_needs_a_user_or_a_message()
    {
        var reporter = await api.CreateUserAsync();

        var response = await reporter.Client.PostAsJsonAsync("/reports", new { reason = "Spam" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_same_open_report_is_only_stored_once()
    {
        var reporter = await api.CreateUserAsync();
        var reported = await api.CreateUserAsync();

        await reporter.Client.PostAsJsonAsync("/reports", new { userId = reported.Id, reason = "Spam" });
        var second = await reporter.Client.PostAsJsonAsync("/reports", new { userId = reported.Id, reason = "Spam" });

        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Single(await ReportsBy(reporter));
    }

    [Fact]
    public async Task A_details_text_over_1000_characters_is_rejected()
    {
        var reporter = await api.CreateUserAsync();
        var reported = await api.CreateUserAsync();

        var response = await reporter.Client.PostAsJsonAsync("/reports", new { userId = reported.Id, reason = "Spam", details = new string('a', 1001) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_reason_is_rejected()
    {
        var reporter = await api.CreateUserAsync();
        var reported = await api.CreateUserAsync();

        var response = await reporter.Client.PostAsJsonAsync("/reports", new { userId = reported.Id, reason = "Boring" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Reporting_without_signing_in_is_unauthorized()
    {
        var response = await api.CreateAnonymousClient().PostAsJsonAsync("/reports", new { userId = Guid.NewGuid(), reason = "Spam" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
