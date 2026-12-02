namespace CampusApi.Api.Features.UniversityEmails.Shared;

public class UniversityEmailOptions
{
    public int CodeLifetimeMinutes { get; set; } = 15;
    public int MaxVerificationAttempts { get; set; } = 5;
    public int ResendCooldownSeconds { get; set; } = 60;
}
