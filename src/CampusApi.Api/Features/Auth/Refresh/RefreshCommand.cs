using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Auth.Tokens;

namespace CampusApi.Api.Features.Auth.Refresh;

public record RefreshCommand(string RefreshToken) : ICommand<AuthTokens?>;
