using CampusApi.Api.Common.Exceptions;

namespace CampusApi.Api.Features.CalendarEvents;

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
        var normalizedTitle = title?.Trim();

        if (string.IsNullOrEmpty(normalizedTitle))
        {
            throw new BadRequestException("Title can't be empty.");
        }

        if (normalizedTitle.Length > CalendarLimits.TitleMaxLength)
        {
            throw new BadRequestException($"Title must be at most {CalendarLimits.TitleMaxLength} characters.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        if (normalizedNotes?.Length > CalendarLimits.NotesMaxLength)
        {
            throw new BadRequestException($"Notes must be at most {CalendarLimits.NotesMaxLength} characters.");
        }

        var normalizedLocation = string.IsNullOrWhiteSpace(location) ? null : location.Trim();

        if (normalizedLocation?.Length > CalendarLimits.LocationMaxLength)
        {
            throw new BadRequestException($"Location must be at most {CalendarLimits.LocationMaxLength} characters.");
        }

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
