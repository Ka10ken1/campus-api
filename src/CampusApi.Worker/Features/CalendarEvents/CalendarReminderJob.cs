using CampusApi.Data;
using CampusApi.Worker.PushNotifications;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.CalendarEvents;

public class CalendarReminderJob(
    CampusDbContext dbContext,
    IPushNotificationSender pushNotificationSender,
    TimeProvider timeProvider
)
{
    public const string JobId = "calendar-reminders";

    private const int BatchSize = 500;

    [DisableConcurrentExecution(60)]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var due = await dbContext.CalendarEvents
            .Where(x => x.RemindAt != null && x.RemindAt <= now && x.ReminderSentAt == null)
            .Where(x => !x.OwnerUser!.IsDeactivated && x.OwnerUser.SuspendedAt == null && x.OwnerUser.DeletedOn == null)
            .OrderBy(x => x.RemindAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var calendarEvent in due)
        {
            var over = calendarEvent.IsAllDay ? calendarEvent.EndsAt <= now : calendarEvent.StartsAt <= now;

            if (!over)
            {
                var when = calendarEvent.IsAllDay ? AllDayWhen(calendarEvent.StartsAt, now) : $"Starts in {StartsInMinutes(calendarEvent.StartsAt, now)} min";
                var body = calendarEvent.Location is null ? when : $"{when} at {calendarEvent.Location}";

                var data = new Dictionary<string, string>
                {
                    ["type"] = "calendar_reminder",
                    ["eventId"] = calendarEvent.Id.ToString()
                };

                if (calendarEvent.StudySessionId is not null)
                {
                    data["studySessionId"] = calendarEvent.StudySessionId.Value.ToString();
                }

                var message = new PushMessage(PushChannels.Reminders, calendarEvent.Title, body, data);

                await pushNotificationSender.SendAsync(new PushNotification([calendarEvent.OwnerUserId], message), cancellationToken);
            }

            calendarEvent.ReminderSentAt = now;

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static int StartsInMinutes(DateTimeOffset startsAt, DateTimeOffset now) =>
        (int)Math.Ceiling((startsAt - now).TotalMinutes);

    private static string AllDayWhen(DateTimeOffset startsAt, DateTimeOffset now)
    {
        var days = (int)Math.Ceiling((startsAt - now).TotalDays);

        return days switch
        {
            <= 0 => "Today",
            1 => "Tomorrow",
            _ => $"In {days} days"
        };
    }
}
