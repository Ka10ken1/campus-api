using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Features.CalendarEvents.Shared;

namespace CampusApi.UnitTests.CalendarEvents;

public class CalendarEventRulesTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 11, 9, 0, 0, TimeSpan.Zero);

    private static CalendarEventRules.ValidatedEvent Validate(
        string? title = "Lecture",
        string? notes = null,
        string? location = null,
        DateTimeOffset? startsAt = null,
        DateTimeOffset? endsAt = null,
        bool isAllDay = false,
        int? reminderMinutesBefore = null)
    {
        var start = startsAt ?? Start;

        return CalendarEventRules.Validate(title, notes, location, start, endsAt ?? start.AddHours(1), isAllDay, reminderMinutesBefore);
    }

    [Fact]
    public void Trims_the_title_and_drops_blank_notes_and_location()
    {
        var calendarEvent = Validate(title: "  Lecture ", notes: "   ", location: "");

        Assert.Equal("Lecture", calendarEvent.Title);
        Assert.Null(calendarEvent.Notes);
        Assert.Null(calendarEvent.Location);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Rejects_a_missing_title(string? title)
    {
        Assert.Throws<BadRequestException>(() => Validate(title: title));
    }

    [Fact]
    public void Rejects_a_title_over_the_limit()
    {
        Assert.Throws<BadRequestException>(() => Validate(title: new string('a', CalendarLimits.TitleMaxLength + 1)));
    }

    [Fact]
    public void Rejects_notes_over_the_limit()
    {
        Assert.Throws<BadRequestException>(() => Validate(notes: new string('a', CalendarLimits.NotesMaxLength + 1)));
    }

    [Fact]
    public void Rejects_a_location_over_the_limit()
    {
        Assert.Throws<BadRequestException>(() => Validate(location: new string('a', CalendarLimits.LocationMaxLength + 1)));
    }

    [Fact]
    public void Rejects_an_end_that_is_not_after_the_start()
    {
        Assert.Throws<BadRequestException>(() => Validate(startsAt: Start, endsAt: Start));
    }

    [Fact]
    public void Rejects_an_event_longer_than_the_limit()
    {
        Assert.Throws<BadRequestException>(() => Validate(startsAt: Start, endsAt: Start + CalendarLimits.MaxDuration + TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void Accepts_an_event_exactly_as_long_as_the_limit()
    {
        Assert.NotNull(Validate(startsAt: Start, endsAt: Start + CalendarLimits.MaxDuration));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(CalendarLimits.MaxReminderMinutes + 1)]
    public void Rejects_a_reminder_outside_the_allowed_range(int minutes)
    {
        Assert.Throws<BadRequestException>(() => Validate(reminderMinutesBefore: minutes));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(CalendarLimits.MaxReminderMinutes)]
    public void Accepts_a_reminder_inside_the_allowed_range(int? minutes)
    {
        Assert.Equal(minutes, Validate(reminderMinutesBefore: minutes).ReminderMinutesBefore);
    }

    [Fact]
    public void Keeps_the_all_day_flag()
    {
        Assert.True(Validate(isAllDay: true).IsAllDay);
    }

    [Fact]
    public void Accepts_a_reminder_later_on_the_day_for_all_day_events()
    {
        var calendarEvent = Validate(endsAt: Start.AddDays(1), isAllDay: true, reminderMinutesBefore: -9 * 60);

        Assert.Equal(-9 * 60, calendarEvent.ReminderMinutesBefore);
    }

    [Fact]
    public void Rejects_a_reminder_after_the_start_for_timed_events()
    {
        Assert.Throws<BadRequestException>(() => Validate(reminderMinutesBefore: -9 * 60));
    }

    [Fact]
    public void Rejects_an_all_day_reminder_past_the_first_day()
    {
        Assert.Throws<BadRequestException>(() => Validate(endsAt: Start.AddDays(1), isAllDay: true, reminderMinutesBefore: CalendarLimits.MinAllDayReminderMinutes - 1));
    }

    [Fact]
    public void Reminds_after_the_start_when_the_minutes_are_negative()
    {
        Assert.Equal(Start.AddHours(9), CalendarEventRules.RemindAt(Start, -9 * 60));
    }

    [Fact]
    public void Reminds_the_given_minutes_before_the_start()
    {
        Assert.Equal(Start.AddMinutes(-30), CalendarEventRules.RemindAt(Start, 30));
    }

    [Fact]
    public void Has_no_reminder_time_without_a_reminder()
    {
        Assert.Null(CalendarEventRules.RemindAt(Start, null));
    }
}
