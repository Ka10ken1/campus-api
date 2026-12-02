using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Validation;

namespace CampusApi.Api.Features.CalendarEvents.Shared;

public static class CalendarEventRules
{
    public record ValidatedEvent(
        string Title,
        string? Notes,
        string? Location,
        DateTimeOffset StartsAt,
        DateTimeOffset EndsAt,
        bool IsAllDay,
        int? ReminderMinutesBefore);

    public static ValidatedEvent Validate(
        string? title,
        string? notes,
        string? location,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        bool isAllDay,
        int? reminderMinutesBefore)
    {
        var normalizedTitle = TextRules.Required(title, "Title", CalendarLimits.TitleMaxLength);
        var normalizedNotes = TextRules.Optional(notes, "Notes", CalendarLimits.NotesMaxLength);
        var normalizedLocation = TextRules.Optional(location, "Location", CalendarLimits.LocationMaxLength);

        var start = startsAt.ToUniversalTime();
        var end = endsAt.ToUniversalTime();

        if (end <= start)
        {
            throw new BadRequestException("The end must be after the start.");
        }

        if (end - start > CalendarLimits.MaxDuration)
        {
            throw new BadRequestException($"An event can last at most {CalendarLimits.MaxDuration.TotalDays} days.");
        }

        var minReminder = isAllDay ? CalendarLimits.MinAllDayReminderMinutes : 0;

        if (reminderMinutesBefore < minReminder || reminderMinutesBefore > CalendarLimits.MaxReminderMinutes)
        {
            throw new BadRequestException($"Reminder must be between {minReminder} and {CalendarLimits.MaxReminderMinutes} minutes.");
        }

        return new ValidatedEvent(normalizedTitle, normalizedNotes, normalizedLocation, start, end, isAllDay, reminderMinutesBefore);
    }

    public static DateTimeOffset? RemindAt(DateTimeOffset startsAt, int? minutesBefore) =>
        minutesBefore is null ? null : startsAt.AddMinutes(-minutesBefore.Value);
}
