using CampusApi.Api.Features.Auth.External;
using CampusApi.Data.Enums;

namespace CampusApi.IntegrationTests.Infrastructure;

public class FakeExternalTokenValidator : IExternalTokenValidator
{
    public AuthProvider Provider => AuthProvider.Google;

    public Task<ExternalIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        ExternalIdentity? identity = idToken.StartsWith("invalid", StringComparison.Ordinal)
            ? null
            : new ExternalIdentity(idToken, $"{idToken}@example.com", true, $"Person {idToken}", null);

        return Task.FromResult(identity);
    }
}
