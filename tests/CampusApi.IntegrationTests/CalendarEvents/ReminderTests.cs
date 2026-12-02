using System.Net;
using System.Text.Json;
using CampusApi.Data.Entities.Calendar;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums.Connections;
using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.CalendarEvents;

[Collection(ApiCollection.Name)]
public class ReminderTests(ApiFixture api)
{
    private static readonly DateTimeOffset Start = new DateTimeOffset(DateTimeOffset.UtcNow.Date, TimeSpan.Zero).AddDays(2).AddHours(10);

    private static async Task<Guid> IdOf(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private Task<CalendarEvent> EventAsync(Guid id) =>
        api.UseDbAsync(db => db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == id));

    private Task<CalendarEvent> SessionEventAsync(Guid sessionId, Guid ownerId) =>
        api.UseDbAsync(db => db.CalendarEvents.AsNoTracking().SingleAsync(x => x.StudySessionId == sessionId && x.OwnerUserId == ownerId));

    private async Task<Guid> CreateSession(TestUser host, TestUser friend, DateTimeOffset startsAt)
    {
        await api.UseDbAsync(async db =>
        {
            db.ConnectionRequests.Add(new ConnectionRequest { Id = Guid.NewGuid(), RequesterUserId = host.Id, ReceiverUserId = friend.Id, Status = ConnectionRequestStatusEnum.Accepted });
            await db.SaveChangesAsync();
        });

        var conversationId = await IdOf(await host.Client.PostAsJsonAsync("/conversations", new { userId = friend.Id }));

        return await IdOf(await host.Client.PostAsJsonAsync("/study-sessions", new
        {
            conversationId,
            title = "Algorithms",
            location = "Library",
            startsAt,
            endsAt = startsAt.AddHours(2),
            inviteeIds = new[] { friend.Id }
        }));
    }

    [Fact]
    public async Task Creating_an_event_with_a_reminder_stores_when_to_remind()
    {
        var user = await api.CreateUserAsync();

        var id = await IdOf(await user.Client.PostAsJsonAsync("/calendar/events", new
        {
            title = "Lecture",
            startsAt = Start,
            endsAt = Start.AddHours(1),
            reminderMinutesBefore = 30
        }));

        var calendarEvent = await EventAsync(id);
        Assert.Equal(Start.AddMinutes(-30), calendarEvent.RemindAt);
        Assert.Null(calendarEvent.ReminderSentAt);
    }

    [Fact]
    public async Task Rescheduling_an_event_moves_the_reminder_and_sends_it_again()
    {
        var user = await api.CreateUserAsync();
        var id = await IdOf(await user.Client.PostAsJsonAsync("/calendar/events", new
        {
            title = "Lecture",
            startsAt = Start,
            endsAt = Start.AddHours(1),
            reminderMinutesBefore = 30
        }));
        await api.UseDbAsync(db => db.CalendarEvents
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.ReminderSentAt, DateTimeOffset.UtcNow)));

        await IdOf(await user.Client.PutAsJsonAsync($"/calendar/events/{id}", new
        {
            title = "Lecture",
            startsAt = Start.AddHours(3),
            endsAt = Start.AddHours(4),
            reminderMinutesBefore = 10
        }));

        var calendarEvent = await EventAsync(id);
        Assert.Equal(Start.AddHours(3).AddMinutes(-10), calendarEvent.RemindAt);
        Assert.Null(calendarEvent.ReminderSentAt);
    }

    [Fact]
    public async Task Removing_the_reminder_clears_when_to_remind()
    {
        var user = await api.CreateUserAsync();
        var id = await IdOf(await user.Client.PostAsJsonAsync("/calendar/events", new
        {
            title = "Lecture",
            startsAt = Start,
            endsAt = Start.AddHours(1),
            reminderMinutesBefore = 30
        }));

        await IdOf(await user.Client.PutAsJsonAsync($"/calendar/events/{id}", new
        {
            title = "Lecture",
            startsAt = Start,
            endsAt = Start.AddHours(1)
        }));

        Assert.Null((await EventAsync(id)).RemindAt);
    }

    [Fact]
    public async Task Study_session_events_get_the_default_reminder()
    {
        var host = await api.CreateUserAsync();
        var friend = await api.CreateUserAsync();
        var sessionId = await CreateSession(host, friend, Start);

        await IdOf(await friend.Client.PutAsJsonAsync($"/study-sessions/{sessionId}/rsvp", new { status = "Going" }));

        foreach (var ownerId in new[] { host.Id, friend.Id })
        {
            var calendarEvent = await SessionEventAsync(sessionId, ownerId);
            Assert.Equal(15, calendarEvent.ReminderMinutesBefore);
            Assert.Equal(Start.AddMinutes(-15), calendarEvent.RemindAt);
        }
    }

    [Fact]
    public async Task Rescheduling_a_study_session_moves_its_reminders()
    {
        var host = await api.CreateUserAsync();
        var friend = await api.CreateUserAsync();
        var sessionId = await CreateSession(host, friend, Start);
        await api.UseDbAsync(db => db.CalendarEvents
            .Where(x => x.StudySessionId == sessionId)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.ReminderSentAt, DateTimeOffset.UtcNow)));

        await IdOf(await host.Client.PutAsJsonAsync($"/study-sessions/{sessionId}", new
        {
            title = "Algorithms",
            location = "Library",
            startsAt = Start.AddDays(1),
            endsAt = Start.AddDays(1).AddHours(2)
        }));

        var calendarEvent = await SessionEventAsync(sessionId, host.Id);
        Assert.Equal(Start.AddDays(1).AddMinutes(-15), calendarEvent.RemindAt);
        Assert.Null(calendarEvent.ReminderSentAt);
    }
}
