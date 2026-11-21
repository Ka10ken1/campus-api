using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CampusApi.Data.Entities.Universities;
using CampusApi.IntegrationTests.Infrastructure;
using NetTopologySuite.Geometries;

namespace CampusApi.IntegrationTests.Discovery;

[Collection(ApiCollection.Name)]
public class DiscoveryMapTests(ApiFixture api)
{
    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static JsonElement Pin(JsonElement map, University university) =>
        map.GetProperty("universities").EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == university.Id);

    private static bool HasPin(JsonElement map, University university) =>
        map.GetProperty("universities").EnumerateArray().Any(x => x.GetProperty("id").GetGuid() == university.Id);

    [Fact]
    public async Task The_map_counts_matching_students_per_university_and_locks_far_ones_on_free()
    {
        var field = await Seed.FieldOfStudyAsync(api);
        var (home, _) = await Seed.UniversityAsync(api, new Point(30.0, 40.0) { SRID = 4326 });
        var (nearby, _) = await Seed.UniversityAsync(api, new Point(30.02, 40.0) { SRID = 4326 });
        var (far, _) = await Seed.UniversityAsync(api, new Point(32.0, 40.0) { SRID = 4326 });
        var viewer = await api.CreateUserAsync("Viewer");
        await Seed.EnrollmentAsync(api, viewer, home, field);

        foreach (var (university, count) in new[] { (home, 2), (nearby, 1), (far, 3) })
        {
            for (var i = 0; i < count; i++)
            {
                await Seed.EnrollmentAsync(api, await api.CreateUserAsync(), university, field);
            }
        }

        var free = await Json(await viewer.Client.GetAsync($"/users/map?fieldOfStudyId={field.Id}"));

        Assert.False(free.GetProperty("allUniversities").GetBoolean());
        Assert.Equal(home.Id, free.GetProperty("homeUniversityId").GetGuid());
        Assert.Equal(5000, free.GetProperty("nearbyRadiusMeters").GetDouble());
        Assert.Equal((2, true), (Pin(free, home).GetProperty("studentCount").GetInt32(), Pin(free, home).GetProperty("isInScope").GetBoolean()));
        Assert.Equal((1, true), (Pin(free, nearby).GetProperty("studentCount").GetInt32(), Pin(free, nearby).GetProperty("isInScope").GetBoolean()));
        Assert.Equal((3, false), (Pin(free, far).GetProperty("studentCount").GetInt32(), Pin(free, far).GetProperty("isInScope").GetBoolean()));
        Assert.Equal(40.0, Pin(free, nearby).GetProperty("latitude").GetDouble(), 6);
        Assert.Equal(30.02, Pin(free, nearby).GetProperty("longitude").GetDouble(), 6);
        Assert.InRange(Pin(free, nearby).GetProperty("distanceMeters").GetDouble(), 1000, 2500);

        await Seed.ProAsync(api, viewer);
        var pro = await Json(await viewer.Client.GetAsync($"/users/map?fieldOfStudyId={field.Id}"));

        Assert.True(pro.GetProperty("allUniversities").GetBoolean());
        Assert.True(Pin(pro, far).GetProperty("isInScope").GetBoolean());
    }

    [Fact]
    public async Task The_map_counts_the_same_students_the_list_shows()
    {
        var field = await Seed.FieldOfStudyAsync(api);
        var (home, _) = await Seed.UniversityAsync(api, new Point(31.0, 41.0) { SRID = 4326 });
        var (nearby, _) = await Seed.UniversityAsync(api, new Point(31.02, 41.0) { SRID = 4326 });
        var viewer = await api.CreateUserAsync("Viewer");
        var visible = await api.CreateUserAsync("Visible");
        var blocked = await api.CreateUserAsync("Blocked");
        var blocksViewer = await api.CreateUserAsync("Blocks viewer");
        var hidden = await api.CreateUserAsync("Hidden");
        var ownUniversityOnly = await api.CreateUserAsync("Own university only");
        await Seed.EnrollmentAsync(api, viewer, home, field);

        foreach (var user in new[] { visible, blocked, blocksViewer, hidden, ownUniversityOnly })
        {
            await Seed.EnrollmentAsync(api, user, nearby, field);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await viewer.Client.PostAsync($"/users/{blocked.Id}/block", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await blocksViewer.Client.PostAsync($"/users/{viewer.Id}/block", null)).StatusCode);
        await hidden.Client.PutAsJsonAsync("/users/me/privacy", new { profileVisibility = "Nobody", messagePermission = "Everyone" });
        await ownUniversityOnly.Client.PutAsJsonAsync("/users/me/privacy", new { profileVisibility = "SameUniversity", messagePermission = "Everyone" });

        var map = await Json(await viewer.Client.GetAsync($"/users/map?fieldOfStudyId={field.Id}"));
        var list = await Json(await viewer.Client.GetAsync($"/users?fieldOfStudyId={field.Id}&universityId={nearby.Id}"));

        Assert.Equal(1, Pin(map, nearby).GetProperty("studentCount").GetInt32());
        Assert.Equal([visible.Id], list.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()));
    }

    [Fact]
    public async Task Filters_narrow_the_counts_and_universities_without_matches_are_left_out()
    {
        var field = await Seed.FieldOfStudyAsync(api);
        var otherField = await Seed.FieldOfStudyAsync(api);
        var (home, _) = await Seed.UniversityAsync(api, new Point(33.0, 42.0) { SRID = 4326 });
        var (nearby, _) = await Seed.UniversityAsync(api, new Point(33.02, 42.0) { SRID = 4326 });
        var viewer = await api.CreateUserAsync("Viewer");
        await Seed.EnrollmentAsync(api, viewer, home, field);
        await Seed.EnrollmentAsync(api, await api.CreateUserAsync("Ana Map"), nearby, otherField);

        var filtered = await Json(await viewer.Client.GetAsync($"/users/map?fieldOfStudyId={field.Id}"));
        var searched = await Json(await viewer.Client.GetAsync($"/users/map?fieldOfStudyId={otherField.Id}&search=ana map"));

        Assert.False(HasPin(filtered, nearby));
        Assert.Equal(0, Pin(filtered, home).GetProperty("studentCount").GetInt32());
        Assert.Equal(1, Pin(searched, nearby).GetProperty("studentCount").GetInt32());
    }

    [Fact]
    public async Task The_map_is_empty_for_a_user_without_an_enrollment()
    {
        var viewer = await api.CreateUserAsync();

        var map = await Json(await viewer.Client.GetAsync("/users/map"));

        Assert.Equal(JsonValueKind.Null, map.GetProperty("homeUniversityId").ValueKind);
        Assert.Empty(map.GetProperty("universities").EnumerateArray());
    }
}
