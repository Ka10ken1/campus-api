using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Enums.Files;
using CampusApi.Data.Enums.ServiceTiers;
using CampusApi.IntegrationTests.Infrastructure;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.StudyPlans;

[Collection(ApiCollection.Name)]
public class StudyPlanTests(ApiFixture api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private static async Task<JsonElement> Json(HttpResponseMessage response, HttpStatusCode status = HttpStatusCode.OK)
    {
        Assert.Equal(status, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static object PlanBody(string kind = "Exam", string title = "Linear Algebra final") => new
    {
        kind,
        title,
        examDate = kind == "Exam" ? Today.AddDays(20) : (DateOnly?)null,
        studyWeekdays = new[] { "Monday", "Wednesday", "Friday" },
        minutesPerDay = 60,
        timeZoneId = "UTC",
        reminderTime = "19:00"
    };

    private static async Task<Guid> CreatePlan(TestUser user, string kind = "Exam") =>
        (await Json(await user.Client.PostAsJsonAsync("/study-plans", PlanBody(kind)))).GetProperty("id").GetGuid();

    private static async Task<Guid> CreateTopic(TestUser user, Guid planId, string title = "Eigenvalues") =>
        (await Json(await user.Client.PostAsJsonAsync($"/study-plans/{planId}/topics", new { title }))).GetProperty("id").GetGuid();

    private Task GrantPro(TestUser user) => api.UseDbAsync(async db =>
    {
        db.ServiceTierGrants.Add(new ServiceTierGrant
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            ServiceTierId = ServiceTierEnum.Pro,
            Source = ServiceTierGrantSourceEnum.Admin,
            StartsAt = DateTimeOffset.UtcNow.AddMinutes(-1),
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
    });

    [Fact]
    public async Task A_student_can_create_read_and_update_a_plan()
    {
        var user = await api.CreateUserAsync();

        var created = await Json(await user.Client.PostAsJsonAsync("/study-plans", PlanBody()));
        var planId = created.GetProperty("id").GetGuid();

        Assert.Equal("Exam", created.GetProperty("kind").GetString());
        Assert.Equal(["Monday", "Wednesday", "Friday"], created.GetProperty("studyWeekdays").EnumerateArray().Select(x => x.GetString()));

        var stored = await api.UseDbAsync(db => db.StudyPlans.AsNoTracking().SingleAsync(x => x.Id == planId));
        Assert.NotNull(stored.NextReminderAt);

        var updated = await Json(await user.Client.PutAsJsonAsync($"/study-plans/{planId}", PlanBody("SelfPaced", "Learn Python")));
        Assert.Equal("Learn Python", updated.GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("examDate").ValueKind);

        var details = await Json(await user.Client.GetAsync($"/study-plans/{planId}"));
        Assert.Equal("SelfPaced", details.GetProperty("plan").GetProperty("kind").GetString());
        Assert.Equal(0, details.GetProperty("topics").GetArrayLength());
    }

    [Fact]
    public async Task Plans_are_private_to_their_owner()
    {
        var owner = await api.CreateUserAsync();
        var other = await api.CreateUserAsync();
        var planId = await CreatePlan(owner);

        Assert.Equal(HttpStatusCode.NotFound, (await other.Client.GetAsync($"/study-plans/{planId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.Client.PostAsJsonAsync($"/study-plans/{planId}/topics", new { title = "Mine" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.Client.DeleteAsync($"/study-plans/{planId}")).StatusCode);
        Assert.Empty((await Json(await other.Client.GetAsync("/study-plans"))).EnumerateArray());
    }

    [Fact]
    public async Task Free_allows_one_active_plan_and_archiving_frees_the_slot()
    {
        var user = await api.CreateUserAsync();
        var first = await CreatePlan(user);

        var blocked = await Json(await user.Client.PostAsJsonAsync("/study-plans", PlanBody()), HttpStatusCode.Forbidden);
        Assert.Equal("ServiceTierLimitReached", blocked.GetProperty("errorCode").GetString());

        await Json(await user.Client.PostAsync($"/study-plans/{first}/archive", null));
        var second = await CreatePlan(user);

        Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsync($"/study-plans/{first}/restore", null)).StatusCode);

        Assert.Equal([second], (await Json(await user.Client.GetAsync("/study-plans"))).EnumerateArray().Select(x => x.GetProperty("id").GetGuid()));
        Assert.Equal([first], (await Json(await user.Client.GetAsync("/study-plans?status=Archived"))).EnumerateArray().Select(x => x.GetProperty("id").GetGuid()));
        Assert.Equal([second, first], (await Json(await user.Client.GetAsync("/study-plans?status=All"))).EnumerateArray().Select(x => x.GetProperty("id").GetGuid()));
    }

    [Fact]
    public async Task Pro_has_no_limit_on_active_plans()
    {
        var user = await api.CreateUserAsync();
        await GrantPro(user);

        for (var i = 0; i < 3; i++)
        {
            await CreatePlan(user);
        }

        Assert.Equal(3, (await Json(await user.Client.GetAsync("/study-plans"))).GetArrayLength());
    }

    [Fact]
    public async Task A_finished_plan_is_read_only_until_restored()
    {
        var user = await api.CreateUserAsync();
        var planId = await CreatePlan(user);

        var completed = await Json(await user.Client.PostAsync($"/study-plans/{planId}/complete", null));
        Assert.NotEqual(JsonValueKind.Null, completed.GetProperty("completedAt").ValueKind);
        Assert.Null((await api.UseDbAsync(db => db.StudyPlans.AsNoTracking().SingleAsync(x => x.Id == planId))).NextReminderAt);

        Assert.Equal(HttpStatusCode.Conflict, (await user.Client.PostAsJsonAsync($"/study-plans/{planId}/topics", new { title = "Late" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await user.Client.PutAsJsonAsync($"/study-plans/{planId}", PlanBody())).StatusCode);

        await Json(await user.Client.PostAsync($"/study-plans/{planId}/restore", null));
        await CreateTopic(user, planId, "Late");
    }

    [Fact]
    public async Task Invalid_plans_are_rejected()
    {
        var user = await api.CreateUserAsync();

        var noExamDate = new { kind = "Exam", title = "Exam", studyWeekdays = new[] { "Monday" }, minutesPerDay = 60, timeZoneId = "UTC" };
        var noDays = new { kind = "SelfPaced", title = "Python", studyWeekdays = Array.Empty<string>(), minutesPerDay = 60, timeZoneId = "UTC" };
        var badZone = new { kind = "SelfPaced", title = "Python", studyWeekdays = new[] { "Monday" }, minutesPerDay = 60, timeZoneId = "Nowhere/Here" };

        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync("/study-plans", noExamDate)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync("/study-plans", noDays)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync("/study-plans", badZone)).StatusCode);
    }

    [Fact]
    public async Task Topics_can_be_added_updated_reordered_and_deleted()
    {
        var user = await api.CreateUserAsync();
        var planId = await CreatePlan(user);
        var first = await CreateTopic(user, planId, "Determinants");
        var second = await CreateTopic(user, planId, "Eigenvalues");

        var updated = await Json(await user.Client.PutAsJsonAsync($"/study-plans/{planId}/topics/{first}", new { title = "Determinants", confidence = "Shaky", estimatedMinutes = 90 }));
        Assert.Equal("Shaky", updated.GetProperty("confidence").GetString());

        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PutAsJsonAsync($"/study-plans/{planId}/topics/order", new { ids = new[] { second } })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.PutAsJsonAsync($"/study-plans/{planId}/topics/order", new { ids = new[] { second, first } })).StatusCode);

        var topics = (await Json(await user.Client.GetAsync($"/study-plans/{planId}"))).GetProperty("topics");
        Assert.Equal([second, first], topics.EnumerateArray().Select(x => x.GetProperty("id").GetGuid()));

        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"/study-plans/{planId}/topics/{second}")).StatusCode);
        Assert.Equal(1, (await Json(await user.Client.GetAsync($"/study-plans/{planId}"))).GetProperty("topics").GetArrayLength());
    }

    [Fact]
    public async Task Topic_attachments_are_stored_with_the_plan_and_removed_with_it()
    {
        var user = await api.CreateUserAsync();
        var planId = await CreatePlan(user);
        var topicId = await CreateTopic(user, planId);
        var fileId = await api.UploadAsync(user, ApiFixture.PdfBytes, "application/pdf", "slides.pdf");

        var attachment = await Json(await user.Client.PostAsJsonAsync($"/study-plans/{planId}/topics/{topicId}/attachments", new { fileId }));
        Assert.Equal("slides.pdf", attachment.GetProperty("file").GetProperty("fileName").GetString());
        Assert.False(string.IsNullOrEmpty(attachment.GetProperty("file").GetProperty("url").GetString()));

        var file = await api.UseDbAsync(db => db.FileObjects.AsNoTracking().SingleAsync(x => x.Id == fileId));
        Assert.True(api.Storage.Exists(FileBucketKeys.StudyPlanFiles, file.StorageKey));

        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync($"/study-plans/{planId}/topics/{topicId}/attachments", new { fileId })).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"/study-plans/{planId}")).StatusCode);

        Assert.False(api.Storage.Exists(FileBucketKeys.StudyPlanFiles, file.StorageKey));
        Assert.Equal(FileStatusEnum.Deleted, (await api.UseDbAsync(db => db.FileObjects.AsNoTracking().SingleAsync(x => x.Id == fileId))).Status);
        Assert.False(await api.UseDbAsync(db => db.StudyPlanTopics.AnyAsync(x => x.Id == topicId)));
    }

    [Fact]
    public async Task Choice_questions_are_graded_by_the_server()
    {
        var user = await api.CreateUserAsync();
        var planId = await CreatePlan(user);
        var topicId = await CreateTopic(user, planId);
        var questions = $"/study-plans/{planId}/topics/{topicId}/questions";

        var question = await Json(await user.Client.PostAsJsonAsync(questions, new
        {
            type = "MultipleChoice",
            title = "Which are eigenvalues of [[2,0],[0,3]]?",
            explanation = "The diagonal entries.",
            answers = new[]
            {
                new { text = "2", isCorrect = true },
                new { text = "3", isCorrect = true },
                new { text = "5", isCorrect = false }
            }
        }));

        var questionId = question.GetProperty("id").GetGuid();
        var answerIds = question.GetProperty("answers").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToList();

        var partial = await Json(await user.Client.PostAsJsonAsync($"{questions}/{questionId}/attempts", new { answerIds = new[] { answerIds[0] } }));
        Assert.False(partial.GetProperty("isCorrect").GetBoolean());

        var right = await Json(await user.Client.PostAsJsonAsync($"{questions}/{questionId}/attempts", new { answerIds = new[] { answerIds[1], answerIds[0] } }));
        Assert.True(right.GetProperty("isCorrect").GetBoolean());

        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync($"{questions}/{questionId}/attempts", new { answerIds = new[] { Guid.NewGuid() } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync($"{questions}/{questionId}/attempts", new { responseText = "2 and 3" })).StatusCode);

        var listed = (await Json(await user.Client.GetAsync(questions))).EnumerateArray().Single();
        Assert.Equal(2, listed.GetProperty("attemptCount").GetInt32());
        Assert.Equal(1, listed.GetProperty("correctAttemptCount").GetInt32());
        Assert.True(listed.GetProperty("lastAttemptCorrect").GetBoolean());
    }

    [Fact]
    public async Task Text_questions_match_accepted_answers_or_need_a_self_grade()
    {
        var user = await api.CreateUserAsync();
        var planId = await CreatePlan(user);
        var topicId = await CreateTopic(user, planId);
        var questions = $"/study-plans/{planId}/topics/{topicId}/questions";

        var questionId = (await Json(await user.Client.PostAsJsonAsync(questions, new
        {
            type = "Text",
            title = "What is a non-zero vector that only gets scaled?",
            answers = new[] { new { text = "Eigenvector" } }
        }))).GetProperty("id").GetGuid();

        var matched = await Json(await user.Client.PostAsJsonAsync($"{questions}/{questionId}/attempts", new { responseText = " eigenvector " }));
        Assert.True(matched.GetProperty("isCorrect").GetBoolean());

        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync($"{questions}/{questionId}/attempts", new { responseText = "a scaled vector" })).StatusCode);

        var selfGraded = await Json(await user.Client.PostAsJsonAsync($"{questions}/{questionId}/attempts", new { responseText = "a scaled vector", isCorrect = false }));
        Assert.False(selfGraded.GetProperty("isCorrect").GetBoolean());
    }

    [Fact]
    public async Task Updating_a_question_keeps_answer_ids_and_can_not_change_its_type()
    {
        var user = await api.CreateUserAsync();
        var planId = await CreatePlan(user);
        var topicId = await CreateTopic(user, planId);
        var questions = $"/study-plans/{planId}/topics/{topicId}/questions";

        var question = await Json(await user.Client.PostAsJsonAsync(questions, new
        {
            type = "SingleChoice",
            title = "det([[1,2],[3,4]])?",
            answers = new[] { new { text = "-2", isCorrect = true }, new { text = "2", isCorrect = false } }
        }));

        var questionId = question.GetProperty("id").GetGuid();
        var keptId = question.GetProperty("answers")[0].GetProperty("id").GetGuid();

        var updated = await Json(await user.Client.PutAsJsonAsync($"{questions}/{questionId}", new
        {
            type = "SingleChoice",
            title = "det([[1,2],[3,4]]) = ?",
            answers = new object[] { new { id = keptId, text = "-2", isCorrect = true }, new { text = "10", isCorrect = false } }
        }));

        var answers = updated.GetProperty("answers").EnumerateArray().ToList();
        Assert.Equal(keptId, answers[0].GetProperty("id").GetGuid());
        Assert.Equal("10", answers[1].GetProperty("text").GetString());
        Assert.Equal(2, await api.UseDbAsync(db => db.StudyPlanQuestionAnswers.CountAsync(x => x.StudyPlanQuestionId == questionId)));

        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PutAsJsonAsync($"{questions}/{questionId}", new
        {
            type = "MultipleChoice",
            title = "det?",
            answers = new[] { new { text = "-2", isCorrect = true }, new { text = "2", isCorrect = false } }
        })).StatusCode);
    }

    [Fact]
    public async Task File_questions_store_the_model_answer_and_the_response_in_the_plan()
    {
        var user = await api.CreateUserAsync();
        var planId = await CreatePlan(user);
        var topicId = await CreateTopic(user, planId);
        var questions = $"/study-plans/{planId}/topics/{topicId}/questions";
        var modelFileId = await api.UploadAsync(user, ApiFixture.PdfBytes, "application/pdf", "solution.pdf");

        var question = await Json(await user.Client.PostAsJsonAsync(questions, new
        {
            type = "File",
            title = "Prove that det(AB) = det(A)det(B).",
            answers = new[] { new { fileId = modelFileId } }
        }));

        Assert.Equal(modelFileId, question.GetProperty("answers")[0].GetProperty("file").GetProperty("id").GetGuid());

        var responseFileId = await api.UploadAsync(user, ApiFixture.JpegBytes);
        var questionId = question.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync($"{questions}/{questionId}/attempts", new { responseFileId })).StatusCode);

        var attempt = await Json(await user.Client.PostAsJsonAsync($"{questions}/{questionId}/attempts", new { responseFileId, isCorrect = true }));
        Assert.Equal(responseFileId, attempt.GetProperty("responseFile").GetProperty("id").GetGuid());

        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"{questions}/{questionId}")).StatusCode);

        var statuses = await api.UseDbAsync(db => db.FileObjects.Where(x => x.Id == modelFileId || x.Id == responseFileId).Select(x => x.Status).ToListAsync());
        Assert.All(statuses, x => Assert.Equal(FileStatusEnum.Deleted, x));
    }

    [Fact]
    public async Task Logging_study_time_tracks_when_topics_were_last_studied()
    {
        var user = await api.CreateUserAsync();
        var planId = await CreatePlan(user);
        var topicId = await CreateTopic(user, planId);
        var entries = $"/study-plans/{planId}/entries";

        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync(entries, new { studiedOn = Today.AddDays(2), minutes = 30, topicIds = new[] { topicId } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync(entries, new { studiedOn = Today, minutes = 30, topicIds = new[] { Guid.NewGuid() } })).StatusCode);

        var older = await Json(await user.Client.PostAsJsonAsync(entries, new { studiedOn = Today.AddDays(-3), minutes = 45, topicIds = new[] { topicId } }));
        var latest = await Json(await user.Client.PostAsJsonAsync(entries, new { studiedOn = Today, minutes = 30, topicIds = new[] { topicId } }));

        Assert.Equal(HttpStatusCode.BadRequest, (await user.Client.PostAsJsonAsync(entries, new { studiedOn = Today, minutes = 1430 })).StatusCode);

        async Task<DateOnly?> LastStudiedOn() =>
            await api.UseDbAsync(db => db.StudyPlanTopics.Where(x => x.Id == topicId).Select(x => x.LastStudiedOn).SingleAsync());

        Assert.Equal(Today, await LastStudiedOn());

        var page = await Json(await user.Client.GetAsync($"{entries}?pageSize=1"));
        Assert.Equal(latest.GetProperty("id").GetGuid(), page.GetProperty("items")[0].GetProperty("id").GetGuid());
        Assert.True(page.GetProperty("hasMore").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"{entries}/{latest.GetProperty("id").GetGuid()}")).StatusCode);
        Assert.Equal(Today.AddDays(-3), await LastStudiedOn());

        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"{entries}/{older.GetProperty("id").GetGuid()}")).StatusCode);
        Assert.Null(await LastStudiedOn());
    }

    [Fact]
    public async Task Plans_come_with_progress_and_the_details_with_what_to_study_today()
    {
        var user = await api.CreateUserAsync();

        var planId = (await Json(await user.Client.PostAsJsonAsync("/study-plans", new
        {
            kind = "Exam",
            title = "Statistics final",
            examDate = Today.AddDays(30),
            studyWeekdays = Enum.GetNames<DayOfWeek>(),
            minutesPerDay = 60,
            timeZoneId = "UTC"
        }))).GetProperty("id").GetGuid();

        var first = await CreateTopic(user, planId, "Distributions");
        await CreateTopic(user, planId, "Hypothesis tests");

        await Json(await user.Client.PostAsJsonAsync($"/study-plans/{planId}/entries", new { studiedOn = Today, minutes = 25, topicIds = new[] { first } }));

        var progress = (await Json(await user.Client.GetAsync("/study-plans"))).EnumerateArray().Single().GetProperty("progress");
        Assert.Equal(30, progress.GetProperty("daysLeft").GetInt32());
        Assert.Equal(25, progress.GetProperty("minutesToday").GetInt32());
        Assert.Equal(2, progress.GetProperty("confidence").GetProperty("notStarted").GetInt32());
        Assert.Equal(1, progress.GetProperty("currentStreak").GetInt32());

        var today = (await Json(await user.Client.GetAsync($"/study-plans/{planId}"))).GetProperty("today");
        Assert.Equal(60, today.GetProperty("plannedMinutes").GetInt32());
        Assert.Equal(35, today.GetProperty("remainingMinutes").GetInt32());
        Assert.Equal(["Distributions"], today.GetProperty("topics").EnumerateArray().Select(x => x.GetProperty("title").GetString()));
    }

    [Fact]
    public async Task After_a_downgrade_only_the_oldest_active_plans_stay_editable()
    {
        var user = await api.CreateUserAsync();
        await GrantPro(user);

        var oldest = await CreatePlan(user);
        var newer = await CreatePlan(user);
        var topicId = await CreateTopic(user, newer);

        await api.UseDbAsync(db => db.ServiceTierGrants
            .Where(x => x.UserId == user.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(g => g.RevokedAt, DateTimeOffset.UtcNow)));

        var plans = (await Json(await user.Client.GetAsync("/study-plans"))).EnumerateArray().ToDictionary(x => x.GetProperty("id").GetGuid(), x => x.GetProperty("isLocked").GetBoolean());
        Assert.False(plans[oldest]);
        Assert.True(plans[newer]);

        var blocked = await Json(await user.Client.PostAsJsonAsync($"/study-plans/{newer}/topics", new { title = "More" }), HttpStatusCode.Forbidden);
        Assert.Equal("ServiceTierLimitReached", blocked.GetProperty("errorCode").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsJsonAsync($"/study-plans/{newer}/entries", new { studiedOn = Today, minutes = 30 })).StatusCode);
        Assert.Equal(0, (await Json(await user.Client.GetAsync($"/study-plans/{newer}"))).GetProperty("today").GetProperty("topics").GetArrayLength());

        await CreateTopic(user, oldest);

        var questions = $"/study-plans/{newer}/topics/{topicId}/questions";
        Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsJsonAsync(questions, new { type = "Text", title = "Q?" })).StatusCode);

        await Json(await user.Client.PostAsync($"/study-plans/{oldest}/archive", null));

        Assert.False((await Json(await user.Client.GetAsync($"/study-plans/{newer}"))).GetProperty("plan").GetProperty("isLocked").GetBoolean());
        await CreateTopic(user, newer, "Unlocked");
    }
}
