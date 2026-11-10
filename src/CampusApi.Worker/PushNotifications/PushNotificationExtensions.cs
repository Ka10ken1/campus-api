using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;

namespace CampusApi.Worker.PushNotifications;

public static class PushNotificationExtensions
{
    public static IServiceCollection AddPushNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("Firebase").Get<FirebaseOptions>() ?? new FirebaseOptions();

        if (!options.IsConfigured)
        {
            return services.AddSingleton<IPushNotificationSender, LoggingPushNotificationSender>();
        }

        var credential = string.IsNullOrWhiteSpace(options.CredentialsJson)
            ? CredentialFactory.FromFile<ServiceAccountCredential>(options.CredentialsPath).ToGoogleCredential()
            : CredentialFactory.FromJson<ServiceAccountCredential>(options.CredentialsJson).ToGoogleCredential();

        FirebaseApp.Create(new AppOptions { Credential = credential });

        return services.AddScoped<IPushNotificationSender, FirebasePushNotificationSender>();
    }
}
