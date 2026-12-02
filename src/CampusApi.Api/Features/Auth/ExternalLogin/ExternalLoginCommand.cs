using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Auth.Tokens;
using CampusApi.Data.Enums.Auth;

namespace CampusApi.Api.Features.Auth.ExternalLogin;

public record ExternalLoginCommand(AuthProviderEnum Provider, string IdToken) : ICommand<AuthTokens>;
