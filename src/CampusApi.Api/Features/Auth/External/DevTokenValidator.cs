using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Auth.External;

// Development only: accepts "dev:<email>" as an id token, anything else goes to Google.
public class DevTokenValidator(GoogleTokenValidator googleValidator) : IExternalTokenValidator
{
    private const string Prefix = "dev:";

    public AuthProvider Provider => AuthProvider.Google;

    public Task<ExternalIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        if (!idToken.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return googleValidator.ValidateAsync(idToken, cancellationToken);
        }

        var email = idToken[Prefix.Length..].Trim();

        if (email.Length == 0)
        {
            return Task.FromResult<ExternalIdentity?>(null);
        }

        var name = email.Split('@')[0];

        return Task.FromResult<ExternalIdentity?>(new ExternalIdentity($"dev-{email}", email, true, name, null));
    }
}
