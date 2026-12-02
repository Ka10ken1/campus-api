namespace CampusApi.Api.Features.CalendarEvents.Shared;

public static class CalendarLimits
{
    public const int TitleMaxLength = 200;
    public const int NotesMaxLength = 2000;
    public const int LocationMaxLength = 500;
    public const int MaxUpcomingEvents = 1000;
    public const int MaxReminderMinutes = 7 * 24 * 60;
    public const int MinAllDayReminderMinutes = -(24 * 60 - 1);
    public const int MaxRangeDays = 62;
    public const int MaxRangeResults = 500;
    public static readonly TimeSpan MaxDuration = TimeSpan.FromDays(14);
}
