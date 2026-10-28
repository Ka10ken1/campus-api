namespace CampusApi.Api.Features.UniversityEmails;

public class UniversityEmailOptions
{
    public required string VerificationUrl { get; set; }
    public int TokenLifetimeHours { get; set; } = 24;
    public int ResendCooldownSeconds { get; set; } = 60;
}
