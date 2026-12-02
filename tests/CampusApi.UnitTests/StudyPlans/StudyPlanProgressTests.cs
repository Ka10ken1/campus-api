using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Enums.StudyPlans;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.UnitTests.StudyPlans;

public class StudyPlanProgressTests
{
    private static readonly DateTimeOffset Wednesday = new(2026, 11, 18, 10, 0, 0, TimeSpan.Zero);

    private static StudyPlan Plan(DateOnly? examDate = null) => new()
    {
        Title = "Plan",
        Kind = examDate is null ? StudyPlanKindEnum.SelfPaced : StudyPlanKindEnum.Exam,
        ExamDate = examDate,
        StudyWeekdays = StudyWeekdaysEnum.Monday | StudyWeekdaysEnum.Wednesday | StudyWeekdaysEnum.Friday,
        MinutesPerDay = 60,
        TimeZoneId = "UTC",
        CreatedAt = new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero)
    };

    private static StudyPlanProgress.Topic Topic(string title, int order, StudyPlanTopicConfidenceEnum confidence, int? estimate = 60, DateOnly? lastStudiedOn = null) =>
        new(Guid.NewGuid(), title, order, confidence, estimate, lastStudiedOn);

    private static StudyPlanProgress.Entry Entry(int day, int minutes) => new(new DateOnly(2026, 11, day), minutes);

    [Theory]
    [InlineData(StudyPlanTopicConfidenceEnum.NotStarted, null, 60)]
    [InlineData(StudyPlanTopicConfidenceEnum.Shaky, 100, 60)]
    [InlineData(StudyPlanTopicConfidenceEnum.Okay, 60, 20)]
    [InlineData(StudyPlanTopicConfidenceEnum.Confident, 600, 0)]
    public void Work_left_on_a_topic_shrinks_with_confidence(StudyPlanTopicConfidenceEnum confidence, int? estimate, int expected)
    {
        Assert.Equal(expected, StudyPlanProgress.Need(Topic("T", 0, confidence, estimate)));
    }

    [Fact]
    public void An_exam_plan_is_behind_by_the_study_days_it_has_not_logged_since_it_started()
    {
        var topics = new[] { Topic("A", 0, StudyPlanTopicConfidenceEnum.NotStarted) };

        var result = StudyPlanProgress.Calculate(Plan(new DateOnly(2026, 12, 20)), topics, [Entry(2, 120), Entry(9, 120), Entry(13, 60)], Wednesday);

        Assert.Equal(StudyPlanScheduleStatus.Behind, result.Progress.Status);
        Assert.Equal(2, result.Progress.DaysBehind);
        Assert.Equal(32, result.Progress.DaysLeft);
    }

    [Fact]
    public void A_self_paced_plan_is_only_measured_against_this_week()
    {
        var result = StudyPlanProgress.Calculate(Plan(), [Topic("A", 0, StudyPlanTopicConfidenceEnum.NotStarted)], [], Wednesday);

        Assert.Equal(1, result.Progress.DaysBehind);
        Assert.Null(result.Progress.DaysLeft);
        Assert.Equal(3, result.Progress.PlannedSessionsThisWeek);
        Assert.Equal(180, result.Progress.PlannedMinutesThisWeek);
    }

    [Fact]
    public void Studying_today_counts_toward_catching_up()
    {
        var result = StudyPlanProgress.Calculate(Plan(), [Topic("A", 0, StudyPlanTopicConfidenceEnum.NotStarted)], [Entry(18, 60)], Wednesday);

        Assert.Equal(0, result.Progress.DaysBehind);
        Assert.Equal(StudyPlanScheduleStatus.OnTrack, result.Progress.Status);
        Assert.Equal(60, result.Progress.MinutesToday);
        Assert.Equal(1, result.Progress.SessionsThisWeek);
    }

    [Fact]
    public void Too_much_left_before_the_exam_is_not_enough_time_and_today_includes_catch_up()
    {
        var topics = new[]
        {
            Topic("A", 0, StudyPlanTopicConfidenceEnum.NotStarted, 100),
            Topic("B", 1, StudyPlanTopicConfidenceEnum.NotStarted, 100),
            Topic("C", 2, StudyPlanTopicConfidenceEnum.NotStarted, 100)
        };

        var result = StudyPlanProgress.Calculate(Plan(new DateOnly(2026, 11, 23)), topics, [], Wednesday);

        Assert.Equal(StudyPlanScheduleStatus.NotEnoughTime, result.Progress.Status);
        Assert.Equal(2, result.Progress.StudyDaysLeft);
        Assert.Equal(150, result.Progress.RequiredMinutesPerDay);
        Assert.Equal(120, result.Today.PlannedMinutes);
        Assert.True(result.Today.IncludesCatchUp);
        Assert.Equal(["A", "B"], result.Today.Topics.Select(x => x.Title));
    }

    [Fact]
    public void Today_works_through_open_topics_in_order_skipping_confident_ones()
    {
        var topics = new[]
        {
            Topic("Done", 0, StudyPlanTopicConfidenceEnum.Confident),
            Topic("First", 1, StudyPlanTopicConfidenceEnum.Okay, 60),
            Topic("Second", 2, StudyPlanTopicConfidenceEnum.NotStarted, 90)
        };

        var result = StudyPlanProgress.Calculate(Plan(new DateOnly(2026, 12, 20)), topics, [], Wednesday);

        Assert.Equal(["First", "Second"], result.Today.Topics.Select(x => x.Title));
        Assert.Equal([20, 40], result.Today.Topics.Select(x => x.Minutes));
        Assert.All(result.Today.Topics, x => Assert.False(x.IsReview));
    }

    [Fact]
    public void Near_the_exam_shaky_topics_come_back_as_review_first()
    {
        var topics = new[]
        {
            Topic("New", 0, StudyPlanTopicConfidenceEnum.NotStarted, 30),
            Topic("Okay", 1, StudyPlanTopicConfidenceEnum.Okay, 60),
            Topic("Shaky", 2, StudyPlanTopicConfidenceEnum.Shaky, 50)
        };

        var result = StudyPlanProgress.Calculate(Plan(new DateOnly(2026, 11, 25)), topics, [], Wednesday);

        Assert.Equal(3, result.Progress.StudyDaysLeft);
        Assert.Equal(["Shaky", "Okay"], result.Today.Topics.Select(x => x.Title));
        Assert.All(result.Today.Topics, x => Assert.True(x.IsReview));
    }

    [Fact]
    public void Self_paced_reviews_the_longest_unstudied_topic_once_everything_is_confident()
    {
        var topics = new[]
        {
            Topic("Recent", 0, StudyPlanTopicConfidenceEnum.Confident, lastStudiedOn: new DateOnly(2026, 11, 16)),
            Topic("Old", 1, StudyPlanTopicConfidenceEnum.Confident, lastStudiedOn: new DateOnly(2026, 11, 2))
        };

        var result = StudyPlanProgress.Calculate(Plan(), topics, [], Wednesday);

        Assert.Equal("Old", result.Today.Topics[0].Title);
        Assert.Equal(StudyPlanProgress.ReviewMinutes, result.Today.Topics[0].Minutes);
        Assert.True(result.Today.Topics[0].IsReview);
    }

    [Fact]
    public void Off_days_have_nothing_planned()
    {
        var tuesday = Wednesday.AddDays(-1);

        var result = StudyPlanProgress.Calculate(Plan(), [Topic("A", 0, StudyPlanTopicConfidenceEnum.NotStarted)], [], tuesday);

        Assert.False(result.Progress.IsStudyDay);
        Assert.Empty(result.Today.Topics);
    }

    [Fact]
    public void The_streak_skips_off_days_and_ends_at_a_missed_study_day()
    {
        var entries = new[] { Entry(16, 30), Entry(15, 20), Entry(13, 60), Entry(11, 45), Entry(6, 60) };

        var result = StudyPlanProgress.Calculate(Plan(), [], entries, Wednesday);

        Assert.Equal(4, result.Progress.CurrentStreak);
    }

    [Fact]
    public void After_the_exam_nothing_is_planned()
    {
        var result = StudyPlanProgress.Calculate(Plan(new DateOnly(2026, 11, 18)), [Topic("A", 0, StudyPlanTopicConfidenceEnum.Shaky)], [], Wednesday);

        Assert.Equal(StudyPlanScheduleStatus.ExamPassed, result.Progress.Status);
        Assert.Equal(0, result.Progress.DaysLeft);
        Assert.Empty(result.Today.Topics);
    }

    [Fact]
    public void Inactive_plans_are_never_behind_and_plan_nothing()
    {
        var plan = Plan();
        plan.ArchivedAt = Wednesday;

        var result = StudyPlanProgress.Calculate(plan, [Topic("A", 0, StudyPlanTopicConfidenceEnum.NotStarted)], [], Wednesday);

        Assert.Equal(0, result.Progress.DaysBehind);
        Assert.Empty(result.Today.Topics);
    }
}
