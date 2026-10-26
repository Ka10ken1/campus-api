using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Auth.Tokens;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Auth.ExternalLogin;

public record ExternalLoginCommand(AuthProvider Provider, string IdToken) : ICommand<AuthTokens?>;
