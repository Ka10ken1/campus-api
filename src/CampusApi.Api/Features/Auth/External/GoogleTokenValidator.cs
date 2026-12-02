using CampusApi.Data.Enums.Auth;
using Google.Apis.Auth;
using Microsoft.Extensions.Options;

namespace CampusApi.Api.Features.Auth.External;

public class GoogleTokenValidator(IOptions<GoogleOptions> options) : IExternalTokenValidator
{
    public AuthProviderEnum Provider => AuthProviderEnum.Google;

    public async Task<ExternalIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        var clientIds = options.Value.ClientIds;

        if (clientIds.Length == 0)
        {
            throw new InvalidOperationException("'Google:ClientIds' is not configured.");
        }

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = clientIds });

            return new ExternalIdentity(payload.Subject, payload.Email, payload.EmailVerified, payload.Name, payload.Picture);
        }
        catch (InvalidJwtException)
        {
            return null;
        }
    }
}
