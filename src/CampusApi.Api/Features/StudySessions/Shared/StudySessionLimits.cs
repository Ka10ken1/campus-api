namespace CampusApi.Api.Features.StudySessions.Shared;

public static class StudySessionLimits
{
    public const int TitleMaxLength = 200;
    public const int LocationMaxLength = 500;
    public const int OnlineUrlMaxLength = 500;
    public const int MaxUpcomingPerConversation = 50;
    public const int MaxInvitees = 20;
    public const int DefaultReminderMinutes = 15;
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(24);
}
