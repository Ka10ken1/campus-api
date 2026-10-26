using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Auth.External;

public interface IExternalTokenValidator
{
    AuthProvider Provider { get; }

    Task<ExternalIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken);
}
