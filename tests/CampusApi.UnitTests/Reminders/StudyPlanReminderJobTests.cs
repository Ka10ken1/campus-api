using CampusApi.Data.Enums.Users;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.StudyPlans;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.PushNotifications;
using CampusApi.Worker.Features.StudyPlans;

namespace CampusApi.UnitTests.Reminders;

public class StudyPlanReminderJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 19, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 11, 18);

    private readonly CampusDbContext _dbContext = TestDb.Create();
    private readonly RecordingPushNotificationSender _sender = new();
    private readonly Guid _ownerId = Guid.NewGuid();

    public StudyPlanReminderJobTests()
    {
        _dbContext.Database.EnsureCreated();
        _dbContext.Users.Add(new User { Id = _ownerId, DisplayName = "Nino" });
        _dbContext.SaveChanges();
    }

    private StudyPlanReminderJob Job => new(_dbContext, _sender, new FixedTimeProvider(Now));

    private StudyPlan AddPlan(DateOnly? examDate = null, bool selfPaced = false, DateTimeOffset? nextReminderAt = null, Guid? ownerId = null, int createdDaysAgo = 10)
    {
        examDate = selfPaced ? null : examDate ?? new DateOnly(2026, 12, 4);

        var plan = new StudyPlan
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerId ?? _ownerId,
            MediaStoreId = Guid.NewGuid(),
            Kind = examDate is null ? StudyPlanKindEnum.SelfPaced : StudyPlanKindEnum.Exam,
            Title = "Linear Algebra final",
            ExamDate = examDate,
            StudyWeekdays = StudyWeekdaysEnum.Monday | StudyWeekdaysEnum.Wednesday | StudyWeekdaysEnum.Friday,
            MinutesPerDay = 60,
            TimeZoneId = "UTC",
            ReminderTime = new TimeOnly(19, 0),
            NextReminderAt = nextReminderAt ?? Now,
            CreatedAt = Now.AddDays(-createdDaysAgo),
            UpdatedAt = Now.AddDays(-10)
        };

        _dbContext.StudyPlans.Add(plan);
        _dbContext.SaveChanges();

        return plan;
    }

    private void Log(StudyPlan plan, int minutes)
    {
        _dbContext.StudyPlanEntries.Add(new StudyPlanEntry { Id = Guid.NewGuid(), StudyPlanId = plan.Id, StudiedOn = Today, Minutes = minutes, CreatedAt = Now });
        _dbContext.SaveChanges();
    }

    [Fact]
    public async Task Reminds_the_owner_and_schedules_the_next_study_day()
    {
        var plan = AddPlan();

        await Job.RunAsync(CancellationToken.None);

        var notification = Assert.Single(_sender.Sent);
        Assert.Equal([_ownerId], notification.UserIds);
        Assert.Equal(PushChannels.Reminders, notification.Message.Channel);
        Assert.Equal("Linear Algebra final", notification.Message.Title);
        Assert.Equal("Exam in 16 days: 60 min of study today.", notification.Message.Body);
        Assert.Equal("study_plan_reminder", notification.Message.Data["type"]);
        Assert.Equal(plan.Id.ToString(), notification.Message.Data["studyPlanId"]);
        Assert.Equal(new DateTimeOffset(2026, 11, 20, 19, 0, 0, TimeSpan.Zero), plan.NextReminderAt);
    }

    [Fact]
    public async Task Says_how_much_is_left_when_some_study_is_already_logged()
    {
        var plan = AddPlan(selfPaced: true);
        Log(plan, 40);

        await Job.RunAsync(CancellationToken.None);

        Assert.Equal("Time to study: 20 min left today.", Assert.Single(_sender.Sent).Message.Body);
    }

    [Fact]
    public async Task Skips_the_reminder_when_today_is_already_done()
    {
        var plan = AddPlan();
        Log(plan, 60);

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_sender.Sent);
        Assert.Equal(new DateTimeOffset(2026, 11, 20, 19, 0, 0, TimeSpan.Zero), plan.NextReminderAt);
    }

    [Fact]
    public async Task Drops_a_reminder_that_is_hours_late_but_still_schedules_the_next()
    {
        var plan = AddPlan(nextReminderAt: Now.AddHours(-3));

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_sender.Sent);
        Assert.Equal(new DateTimeOffset(2026, 11, 20, 19, 0, 0, TimeSpan.Zero), plan.NextReminderAt);
    }

    [Fact]
    public async Task Stops_reminding_once_the_exam_is_reached()
    {
        var plan = AddPlan(examDate: new DateOnly(2026, 11, 19));

        await Job.RunAsync(CancellationToken.None);

        Assert.Equal("Exam tomorrow: 60 min of study today.", Assert.Single(_sender.Sent).Message.Body);
        Assert.Null(plan.NextReminderAt);
    }

    [Fact]
    public async Task Ignores_reminders_that_are_not_due_and_owners_who_are_suspended()
    {
        var suspendedId = Guid.NewGuid();
        _dbContext.Users.Add(new User { Id = suspendedId, DisplayName = "Gio", StatusId = UserStatusEnum.Suspended });
        _dbContext.SaveChanges();

        AddPlan(nextReminderAt: Now.AddMinutes(5));
        AddPlan(ownerId: suspendedId);

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task Plans_over_the_free_limit_are_not_reminded_but_stay_scheduled()
    {
        var oldest = AddPlan(createdDaysAgo: 20);
        var locked = AddPlan(createdDaysAgo: 5);

        await Job.RunAsync(CancellationToken.None);

        Assert.Equal(oldest.Id.ToString(), Assert.Single(_sender.Sent).Message.Data["studyPlanId"]);
        Assert.Equal(new DateTimeOffset(2026, 11, 20, 19, 0, 0, TimeSpan.Zero), locked.NextReminderAt);
    }
}
