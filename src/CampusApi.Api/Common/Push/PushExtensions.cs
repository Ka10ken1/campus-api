using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;

namespace CampusApi.Api.Common.Push;

public static class PushExtensions
{
    public static IServiceCollection AddPush(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("Firebase").Get<FirebaseOptions>() ?? new FirebaseOptions();

        if (!options.IsConfigured)
        {
            services.AddSingleton<IPushSender, NoOpPushSender>();

            return services;
        }

        var credential = string.IsNullOrWhiteSpace(options.CredentialsJson)
            ? CredentialFactory.FromFile<ServiceAccountCredential>(options.CredentialsPath).ToGoogleCredential()
            : CredentialFactory.FromJson<ServiceAccountCredential>(options.CredentialsJson).ToGoogleCredential();

        FirebaseApp.Create(new AppOptions { Credential = credential });

        services.AddSingleton<PushQueue>();
        services.AddSingleton<IPushSender>(x => x.GetRequiredService<PushQueue>());
        services.AddHostedService<PushDispatcher>();

        return services;
    }
}
