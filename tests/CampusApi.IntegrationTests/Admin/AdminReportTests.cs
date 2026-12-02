using System.Net;
using System.Text.Json;
using CampusApi.Data.Enums.Moderation;
using CampusApi.Data.Enums.Users;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Admin;

[Collection(ApiCollection.Name)]
public class AdminReportTests(ApiFixture api)
{
    private async Task<Guid> ReportAsync(TestUser reporter, TestUser reported, string reason = "Harassment", string? details = null)
    {
        await reporter.Client.PostAsJsonAsync("/reports", new { userId = reported.Id, reason, details });

        return await api.UseDbAsync(db => db.UserReports
            .Where(x => x.ReporterUserId == reporter.Id && x.ReportedUserId == reported.Id)
            .Select(x => x.Id)
            .SingleAsync());
    }

    private static async Task<JsonElement> ListAsync(TestUser admin, string query)
    {
        var response = await admin.Client.GetAsync($"/admin/reports?{query}");

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Admin_endpoints_reject_requests_without_a_token()
    {
        var response = await api.CreateAnonymousClient().GetAsync("/admin/reports");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_endpoints_reject_normal_users()
    {
        var user = await api.CreateUserAsync();
        var reportId = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.GetAsync("/admin/reports")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsJsonAsync($"/admin/reports/{reportId}/resolve", new { resolution = "Dismissed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsJsonAsync($"/admin/users/{user.Id}/suspend", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsync($"/admin/users/{user.Id}/unsuspend", null)).StatusCode);
    }

    [Fact]
    public async Task A_user_who_stops_being_an_admin_loses_access_straight_away()
    {
        var admin = await api.CreateAdminAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.Client.GetAsync("/admin/reports")).StatusCode);

        await api.UseDbAsync(db => db.Users.Where(x => x.Id == admin.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Role, UserRoleEnum.User)));

        Assert.Equal(HttpStatusCode.Forbidden, (await admin.Client.GetAsync("/admin/reports")).StatusCode);
    }

    [Fact]
    public async Task An_admin_sees_open_reports_with_who_reported_whom_and_why()
    {
        var admin = await api.CreateAdminAsync();
        var reporter = await api.CreateUserAsync("Reporter");
        var reported = await api.CreateUserAsync("Reported");
        var reportId = await ReportAsync(reporter, reported, "Spam", "Sends ads");

        var page = await ListAsync(admin, $"reportedUserId={reported.Id}");

        var report = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(reportId, report.GetProperty("id").GetGuid());
        Assert.Equal("Reporter", report.GetProperty("reporter").GetProperty("displayName").GetString());
        Assert.Equal("Reported", report.GetProperty("reportedUser").GetProperty("displayName").GetString());
        Assert.Equal("Spam", report.GetProperty("reason").GetString());
        Assert.Equal("Sends ads", report.GetProperty("details").GetString());
        Assert.Equal("Open", report.GetProperty("status").GetString());
        Assert.False(report.GetProperty("reportedUserSuspended").GetBoolean());
    }

    [Fact]
    public async Task Open_reports_are_listed_oldest_first()
    {
        var admin = await api.CreateAdminAsync();
        var reported = await api.CreateUserAsync();
        var first = await api.CreateUserAsync();
        var second = await api.CreateUserAsync();
        var firstId = await ReportAsync(first, reported);
        await Task.Delay(20);
        var secondId = await ReportAsync(second, reported);

        var page = await ListAsync(admin, $"reportedUserId={reported.Id}");

        Assert.Equal([firstId, secondId], page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()));
    }

    [Fact]
    public async Task Listing_pages_through_the_reports()
    {
        var admin = await api.CreateAdminAsync();
        var reported = await api.CreateUserAsync();
        for (var i = 0; i < 3; i++)
        {
            await ReportAsync(await api.CreateUserAsync(), reported);
        }

        var first = await ListAsync(admin, $"reportedUserId={reported.Id}&pageSize=2&page=1");
        var second = await ListAsync(admin, $"reportedUserId={reported.Id}&pageSize=2&page=2");

        Assert.Equal(2, first.GetProperty("items").GetArrayLength());
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        Assert.Equal(1, second.GetProperty("items").GetArrayLength());
        Assert.False(second.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task Resolving_a_report_records_who_reviewed_it_and_moves_it_out_of_the_open_list()
    {
        var admin = await api.CreateAdminAsync();
        var reporter = await api.CreateUserAsync();
        var reported = await api.CreateUserAsync();
        var reportId = await ReportAsync(reporter, reported);

        var response = await admin.Client.PostAsJsonAsync($"/admin/reports/{reportId}/resolve", new { resolution = "Dismissed", note = "  Not abuse  " });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await ListAsync(admin, $"reportedUserId={reported.Id}")).GetProperty("items").EnumerateArray());
        var dismissed = Assert.Single((await ListAsync(admin, $"reportedUserId={reported.Id}&status=Dismissed")).GetProperty("items").EnumerateArray());
        Assert.Equal("Admin", dismissed.GetProperty("reviewedBy").GetString());
        Assert.Equal("Not abuse", dismissed.GetProperty("reviewNote").GetString());
        Assert.NotEqual(JsonValueKind.Null, dismissed.GetProperty("reviewedAt").ValueKind);
    }

    [Fact]
    public async Task Resolving_a_report_is_written_to_the_audit_trail()
    {
        var admin = await api.CreateAdminAsync();
        var reported = await api.CreateUserAsync();
        var reportId = await ReportAsync(await api.CreateUserAsync(), reported);

        await admin.Client.PostAsJsonAsync($"/admin/reports/{reportId}/resolve", new { resolution = "ActionTaken", note = "Warned" });

        var action = await api.UseDbAsync(db => db.AdminActions.SingleAsync(x => x.ReportId == reportId));
        Assert.Equal(admin.Id, action.AdminUserId);
        Assert.Equal(AdminActionTypeEnum.ResolveReport, action.Type);
        Assert.Equal(reported.Id, action.TargetUserId);
        Assert.Equal("Warned", action.Note);
    }

    [Fact]
    public async Task A_report_cannot_be_resolved_twice()
    {
        var admin = await api.CreateAdminAsync();
        var reportId = await ReportAsync(await api.CreateUserAsync(), await api.CreateUserAsync());
        await admin.Client.PostAsJsonAsync($"/admin/reports/{reportId}/resolve", new { resolution = "Dismissed" });

        var again = await admin.Client.PostAsJsonAsync($"/admin/reports/{reportId}/resolve", new { resolution = "ActionTaken" });

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Theory]
    [InlineData("Open")]
    [InlineData("Maybe")]
    public async Task A_report_can_only_be_resolved_as_dismissed_or_action_taken(string resolution)
    {
        var admin = await api.CreateAdminAsync();
        var reportId = await ReportAsync(await api.CreateUserAsync(), await api.CreateUserAsync());

        var response = await admin.Client.PostAsJsonAsync($"/admin/reports/{reportId}/resolve", new { resolution });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Resolving_a_report_that_does_not_exist_is_not_found()
    {
        var admin = await api.CreateAdminAsync();

        var response = await admin.Client.PostAsJsonAsync($"/admin/reports/{Guid.NewGuid()}/resolve", new { resolution = "Dismissed" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_note_over_1000_characters_is_rejected()
    {
        var admin = await api.CreateAdminAsync();
        var reportId = await ReportAsync(await api.CreateUserAsync(), await api.CreateUserAsync());

        var response = await admin.Client.PostAsJsonAsync($"/admin/reports/{reportId}/resolve", new { resolution = "Dismissed", note = new string('a', 1001) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
