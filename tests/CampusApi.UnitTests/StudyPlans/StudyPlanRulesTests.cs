using CampusApi.Data.Domain.StudyPlans;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Enums.StudyPlans;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.UnitTests.StudyPlans;

public class StudyPlanRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 10, 0, 0, TimeSpan.Zero);

    private static StudyPlanRules.ValidatedPlan Validate(
        StudyPlanKindEnum kind = StudyPlanKindEnum.Exam,
        DateOnly? examDate = null,
        List<DayOfWeek>? days = null,
        int minutesPerDay = 60,
        string timeZoneId = "Europe/Berlin",
        DateOnly? currentExamDate = null) =>
        StudyPlanRules.Validate(
            kind,
            "  Linear Algebra  ",
            "   ",
            kind == StudyPlanKindEnum.Exam ? examDate ?? new DateOnly(2026, 12, 10) : examDate,
            days ?? [DayOfWeek.Monday, DayOfWeek.Wednesday],
            minutesPerDay,
            timeZoneId,
            new TimeOnly(19, 0, 30),
            currentExamDate,
            Now);

    [Fact]
    public void Normalizes_a_valid_plan()
    {
        var plan = Validate();

        Assert.Equal("Linear Algebra", plan.Title);
        Assert.Null(plan.Notes);
        Assert.Equal(StudyWeekdaysEnum.Monday | StudyWeekdaysEnum.Wednesday, plan.StudyWeekdays);
        Assert.Equal(new TimeOnly(19, 0), plan.ReminderTime);
    }

    [Fact]
    public void An_exam_plan_needs_a_date_that_is_not_in_the_past()
    {
        Assert.Throws<BadRequestException>(() => StudyPlanRules.Validate(
            StudyPlanKindEnum.Exam, "Exam", null, null, [DayOfWeek.Monday], 60, "UTC", null, null, Now));

        Assert.Throws<BadRequestException>(() => Validate(examDate: new DateOnly(2026, 11, 17)));
    }

    [Fact]
    public void An_unchanged_exam_date_in_the_past_is_still_accepted()
    {
        var past = new DateOnly(2026, 11, 1);

        Assert.Equal(past, Validate(examDate: past, currentExamDate: past).ExamDate);
    }

    [Fact]
    public void A_self_paced_plan_has_no_exam_date()
    {
        Assert.Throws<BadRequestException>(() => Validate(StudyPlanKindEnum.SelfPaced, examDate: new DateOnly(2026, 12, 1)));

        Assert.Null(Validate(StudyPlanKindEnum.SelfPaced).ExamDate);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(1441)]
    public void Rejects_minutes_per_day_out_of_range(int minutes)
    {
        Assert.Throws<BadRequestException>(() => Validate(minutesPerDay: minutes));
    }

    [Fact]
    public void Needs_at_least_one_study_day()
    {
        Assert.Throws<BadRequestException>(() => Validate(days: []));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Mars/Olympus_Mons")]
    public void Rejects_unknown_time_zones(string timeZoneId)
    {
        Assert.Throws<BadRequestException>(() => Validate(timeZoneId: timeZoneId));
    }

    [Fact]
    public void Weekdays_round_trip_starting_on_monday()
    {
        List<DayOfWeek> days = [DayOfWeek.Sunday, DayOfWeek.Friday, DayOfWeek.Monday];

        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Friday, DayOfWeek.Sunday], StudyPlanRules.FromWeekdays(StudyPlanRules.ToWeekdays(days)));
    }

    private static StudyPlan Plan(StudyWeekdaysEnum weekdays, TimeOnly? reminderTime, DateOnly? examDate = null) => new()
    {
        Title = "Plan",
        TimeZoneId = "Europe/Berlin",
        Kind = examDate is null ? StudyPlanKindEnum.SelfPaced : StudyPlanKindEnum.Exam,
        ExamDate = examDate,
        StudyWeekdays = weekdays,
        MinutesPerDay = 60,
        ReminderTime = reminderTime
    };

    [Fact]
    public void Next_reminder_is_today_when_the_time_has_not_passed()
    {
        var plan = Plan(StudyWeekdaysEnum.Wednesday, new TimeOnly(19, 0));

        Assert.Equal(new DateTimeOffset(2026, 11, 18, 18, 0, 0, TimeSpan.Zero), StudyPlanSchedule.NextReminderAt(plan, Now));
    }

    [Fact]
    public void Next_reminder_moves_to_the_next_study_day_once_today_has_passed()
    {
        var plan = Plan(StudyWeekdaysEnum.Wednesday | StudyWeekdaysEnum.Friday, new TimeOnly(9, 0));

        Assert.Equal(new DateTimeOffset(2026, 11, 20, 8, 0, 0, TimeSpan.Zero), StudyPlanSchedule.NextReminderAt(plan, Now));
    }

    [Fact]
    public void Next_reminder_uses_the_local_offset_across_daylight_saving()
    {
        var plan = Plan(StudyWeekdaysEnum.Monday, new TimeOnly(19, 0));
        var beforeSummerTime = new DateTimeOffset(2026, 3, 27, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(new DateTimeOffset(2026, 3, 30, 17, 0, 0, TimeSpan.Zero), StudyPlanSchedule.NextReminderAt(plan, beforeSummerTime));
    }

    [Fact]
    public void There_is_no_reminder_without_a_time_after_the_exam_or_on_inactive_plans()
    {
        Assert.Null(StudyPlanSchedule.NextReminderAt(Plan(StudyWeekdaysEnum.Wednesday, null), Now));
        Assert.Null(StudyPlanSchedule.NextReminderAt(Plan(StudyWeekdaysEnum.Friday, new TimeOnly(19, 0), examDate: new DateOnly(2026, 11, 19)), Now));

        var archived = Plan(StudyWeekdaysEnum.Wednesday, new TimeOnly(19, 0));
        archived.ArchivedAt = Now;

        Assert.Null(StudyPlanSchedule.NextReminderAt(archived, Now));
    }
}
