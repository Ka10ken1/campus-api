using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.Universities;
using CampusApi.IntegrationTests.Infrastructure;
using NetTopologySuite.Geometries;

namespace CampusApi.IntegrationTests.Discovery;

[Collection(ApiCollection.Name)]
public class DiscoverUsersTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static List<Guid> Ids(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToList();

    private async Task<(TestUser Viewer, University University, FieldOfStudy Field)> ViewerAsync(double longitude)
    {
        var field = await Seed.FieldOfStudyAsync(api);
        var (university, _) = await Seed.UniversityAsync(api, new Point(longitude, 42.0) { SRID = 4326 });
        var viewer = await api.CreateUserAsync("Viewer");
        await Seed.EnrollmentAsync(api, viewer, university, field);

        return (viewer, university, field);
    }

    private async Task<TestUser> StudentAsync(string displayName, University university, FieldOfStudy field)
    {
        var student = await api.CreateUserAsync(displayName);
        await Seed.EnrollmentAsync(api, student, university, field);

        return student;
    }

    [Fact]
    public async Task Search_matches_any_part_of_the_name_ignoring_case()
    {
        var (viewer, university, field) = await ViewerAsync(33.0);
        var ana = await StudentAsync("Ana Beridze", university, field);
        await StudentAsync("Nino Kapanadze", university, field);

        var page = await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}&search=BERID"));

        Assert.Equal([ana.Id], Ids(page));
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    public async Task Search_treats_wildcard_characters_as_plain_text(string wildcard)
    {
        var (viewer, university, field) = await ViewerAsync(33.5);
        var literal = await StudentAsync($"Ana{wildcard}B", university, field);
        await StudentAsync("Ana Beridze", university, field);

        var page = await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}&search={Uri.EscapeDataString($"ana{wildcard}")}"));

        Assert.Equal([literal.Id], Ids(page));
    }

    [Fact]
    public async Task Pages_follow_one_ranking_without_repeating_anyone()
    {
        var (viewer, university, field) = await ViewerAsync(34.0);
        var students = new List<Guid>();

        for (var i = 0; i < 5; i++)
        {
            students.Add((await StudentAsync($"Student {i}", university, field)).Id);
        }

        var first = await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}&page=1&pageSize=2"));
        var second = await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}&page=2&pageSize=2"));
        var third = await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}&page=3&pageSize=2"));

        var seen = Ids(first).Concat(Ids(second)).Concat(Ids(third)).ToList();
        Assert.Equal(seen.Count, seen.Distinct().Count());
        Assert.Equal(students.Order(), seen.Order());
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        Assert.True(second.GetProperty("hasMore").GetBoolean());
        Assert.False(third.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task Someone_who_blocks_the_viewer_while_they_page_drops_out_of_later_pages()
    {
        var (viewer, university, field) = await ViewerAsync(34.5);
        var students = new List<TestUser>();

        for (var i = 0; i < 4; i++)
        {
            students.Add(await StudentAsync($"Student {i}", university, field));
        }

        var first = Ids(await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}&page=1&pageSize=2")));
        var blocker = students.First(x => !first.Contains(x.Id));
        Assert.Equal(HttpStatusCode.NoContent, (await blocker.Client.PostAsync($"/users/{viewer.Id}/block", null)).StatusCode);

        var second = Ids(await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}&page=2&pageSize=2")));

        Assert.DoesNotContain(blocker.Id, second);
        Assert.Single(second);
    }

    [Fact]
    public async Task The_first_page_always_reflects_the_latest_changes()
    {
        var (viewer, university, field) = await ViewerAsync(35.0);
        await StudentAsync("Early", university, field);
        await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}"));

        var late = await StudentAsync("Late", university, field);
        var page = await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}"));

        Assert.Contains(late.Id, Ids(page));
    }
}
