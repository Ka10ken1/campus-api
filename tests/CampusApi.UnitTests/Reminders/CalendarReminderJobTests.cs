using CampusApi.Data.Enums.Users;
using CampusApi.Data;
using CampusApi.Data.Entities.Calendar;
using CampusApi.Data.Entities.Users;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.PushNotifications;
using CampusApi.Worker.Features.CalendarEvents;

namespace CampusApi.UnitTests.Reminders;

public class CalendarReminderJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 9, 0, 0, TimeSpan.Zero);

    private readonly CampusDbContext _dbContext = TestDb.Create();
    private readonly RecordingPushNotificationSender _sender = new();
    private readonly Guid _ownerId = Guid.NewGuid();

    public CalendarReminderJobTests()
    {
        _dbContext.Users.Add(new User { Id = _ownerId, DisplayName = "Nino" });
        _dbContext.SaveChanges();
    }

    private CalendarReminderJob Job => new(_dbContext, _sender, new FixedTimeProvider(Now));

    private CalendarEvent AddEvent(DateTimeOffset startsAt, int? reminderMinutesBefore = 15, string? location = null, Guid? studySessionId = null, DateTimeOffset? reminderSentAt = null, bool isAllDay = false)
    {
        var calendarEvent = new CalendarEvent
        {
            Id = Guid.NewGuid(),
            OwnerUserId = _ownerId,
            Title = "Algorithms lecture",
            Location = location,
            StartsAt = startsAt,
            EndsAt = isAllDay ? startsAt.AddDays(1) : startsAt.AddHours(1),
            IsAllDay = isAllDay,
            ReminderMinutesBefore = reminderMinutesBefore,
            RemindAt = reminderMinutesBefore is null ? null : startsAt.AddMinutes(-reminderMinutesBefore.Value),
            ReminderSentAt = reminderSentAt,
            StudySessionId = studySessionId,
            CreatedAt = Now.AddDays(-1)
        };

        _dbContext.CalendarEvents.Add(calendarEvent);
        _dbContext.SaveChanges();

        return calendarEvent;
    }

    [Fact]
    public async Task Sends_a_due_reminder_to_the_owner_and_marks_it_sent()
    {
        var calendarEvent = AddEvent(Now.AddMinutes(10), location: "Room 101");

        await Job.RunAsync(CancellationToken.None);

        var notification = Assert.Single(_sender.Sent);
        Assert.Equal([_ownerId], notification.UserIds);
        Assert.Equal(PushChannels.Reminders, notification.Message.Channel);
        Assert.Equal("Algorithms lecture", notification.Message.Title);
        Assert.Equal("Starts in 10 min at Room 101", notification.Message.Body);
        Assert.Equal(Now, calendarEvent.ReminderSentAt);
    }

    [Fact]
    public async Task Includes_the_event_and_session_ids_in_the_data()
    {
        var sessionId = Guid.NewGuid();
        var calendarEvent = AddEvent(Now.AddMinutes(5), studySessionId: sessionId);

        await Job.RunAsync(CancellationToken.None);

        var data = Assert.Single(_sender.Sent).Message.Data;
        Assert.Equal("calendar_reminder", data["type"]);
        Assert.Equal(calendarEvent.Id.ToString(), data["eventId"]);
        Assert.Equal(sessionId.ToString(), data["studySessionId"]);
    }

    [Fact]
    public async Task Skips_reminders_that_are_not_due_yet()
    {
        var calendarEvent = AddEvent(Now.AddMinutes(30));

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_sender.Sent);
        Assert.Null(calendarEvent.ReminderSentAt);
    }

    [Fact]
    public async Task Skips_events_without_a_reminder()
    {
        AddEvent(Now.AddMinutes(5), reminderMinutesBefore: null);

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task Does_not_send_a_reminder_twice()
    {
        AddEvent(Now.AddMinutes(5), reminderSentAt: Now.AddMinutes(-10));

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task Marks_events_that_already_started_without_sending()
    {
        var calendarEvent = AddEvent(Now.AddMinutes(-5));

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_sender.Sent);
        Assert.Equal(Now, calendarEvent.ReminderSentAt);
    }

    [Fact]
    public async Task Skips_deactivated_owners()
    {
        _dbContext.Users.Find(_ownerId)!.StatusId = UserStatusEnum.Deactivated;
        _dbContext.SaveChanges();
        AddEvent(Now.AddMinutes(5));

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task Sends_an_all_day_reminder_on_the_morning_of_the_event()
    {
        var calendarEvent = AddEvent(Now.AddHours(-9), reminderMinutesBefore: -9 * 60, location: "Campus", isAllDay: true);

        await Job.RunAsync(CancellationToken.None);

        Assert.Equal("Today at Campus", Assert.Single(_sender.Sent).Message.Body);
        Assert.Equal(Now, calendarEvent.ReminderSentAt);
    }

    [Theory]
    [InlineData(15, "Tomorrow")]
    [InlineData(39, "In 2 days")]
    public async Task Says_how_many_days_until_an_all_day_event(int hoursUntilStart, string body)
    {
        AddEvent(Now.AddHours(hoursUntilStart), reminderMinutesBefore: hoursUntilStart * 60, isAllDay: true);

        await Job.RunAsync(CancellationToken.None);

        Assert.Equal(body, Assert.Single(_sender.Sent).Message.Body);
    }

    [Fact]
    public async Task Marks_all_day_events_that_already_ended_without_sending()
    {
        var calendarEvent = AddEvent(Now.AddDays(-2), reminderMinutesBefore: -9 * 60, isAllDay: true);

        await Job.RunAsync(CancellationToken.None);

        Assert.Empty(_sender.Sent);
        Assert.Equal(Now, calendarEvent.ReminderSentAt);
    }
}
