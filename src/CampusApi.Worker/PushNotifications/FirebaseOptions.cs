namespace CampusApi.Worker.PushNotifications;

public class FirebaseOptions
{
    public string CredentialsPath { get; set; } = string.Empty;
    public string CredentialsJson { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(CredentialsPath) || !string.IsNullOrWhiteSpace(CredentialsJson);
}
