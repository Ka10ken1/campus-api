using CampusApi.Data.Enums.Auth;

namespace CampusApi.Api.Features.Auth.External;

public interface IExternalTokenValidator
{
    AuthProviderEnum Provider { get; }

    Task<ExternalIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken);
}
