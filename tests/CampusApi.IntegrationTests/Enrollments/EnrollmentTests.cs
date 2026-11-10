using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.Universities;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Enrollments;

[Collection(ApiCollection.Name)]
public class EnrollmentTests(ApiFixture api)
{
    private record Setup(TestUser User, UniversityEmail Email, FieldOfStudy Field);

    private async Task<Setup> NewStudentAsync()
    {
        var (university, _) = await Seed.UniversityAsync(api);
        var user = await api.CreateUserAsync();

        return new Setup(user, await Seed.VerifiedEmailAsync(api, user, university), await Seed.FieldOfStudyAsync(api));
    }

    private static Task<HttpResponseMessage> Enroll(Setup setup, int startYear = 2024) =>
        setup.User.Client.PostAsJsonAsync("/enrollments", new
        {
            universityEmailId = setup.Email.Id,
            fieldOfStudyId = setup.Field.Id,
            degreeLevel = "Bachelor",
            startYear,
            expectedGraduationYear = startYear + 4
        });

    [Fact]
    public async Task A_verified_student_can_enroll()
    {
        var student = await NewStudentAsync();

        var response = await Enroll(student);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_second_active_enrollment_is_a_conflict()
    {
        var student = await NewStudentAsync();
        await Enroll(student);

        var response = await Enroll(student);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(1, await ActiveEnrollments(student));
    }

    [Fact]
    public async Task Enrollments_sent_at_the_same_moment_create_only_one()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var student = await NewStudentAsync();

            var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Enroll(student)));

            Assert.Single(responses, x => x.StatusCode == HttpStatusCode.OK);
            Assert.All(responses.Where(x => x.StatusCode != HttpStatusCode.OK), x => Assert.Equal(HttpStatusCode.Conflict, x.StatusCode));
            Assert.Equal(1, await ActiveEnrollments(student));
        }
    }

    [Fact]
    public async Task After_ending_an_enrollment_the_student_can_enroll_again()
    {
        var student = await NewStudentAsync();
        var first = await (await Enroll(student)).Content.ReadFromJsonAsync<JsonElement>();

        var ended = await student.User.Client.PatchAsync($"/enrollments/{first.GetProperty("id").GetGuid()}/end", null);
        var second = await Enroll(student);

        Assert.Equal(HttpStatusCode.NoContent, ended.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(1, await ActiveEnrollments(student));
    }

    [Fact]
    public async Task An_unverified_university_email_cannot_be_used()
    {
        var student = await NewStudentAsync();
        await api.UseDbAsync(db => db.UniversityEmails
            .Where(x => x.Id == student.Email.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.VerifiedAt, (DateTimeOffset?)null)));

        var response = await Enroll(student);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Someone_else_cannot_use_a_university_email()
    {
        var student = await NewStudentAsync();
        var other = await api.CreateUserAsync();

        var response = await other.Client.PostAsJsonAsync("/enrollments", new
        {
            universityEmailId = student.Email.Id,
            fieldOfStudyId = student.Field.Id,
            degreeLevel = "Bachelor",
            startYear = 2024
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(1900)]
    [InlineData(2100)]
    public async Task An_implausible_start_year_is_rejected(int startYear)
    {
        var student = await NewStudentAsync();

        var response = await Enroll(student, startYear);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private Task<int> ActiveEnrollments(Setup setup) =>
        api.UseDbAsync(db => db.Enrollments.CountAsync(x => x.UserId == setup.User.Id && x.EndedAt == null));
}
