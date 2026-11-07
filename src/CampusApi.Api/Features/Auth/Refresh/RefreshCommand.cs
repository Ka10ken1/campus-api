using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Auth.Tokens;
using CampusApi.Data.Entities.Auth;

namespace CampusApi.Api.Features.Auth.Refresh;

public record RefreshCommand(string RefreshToken) : ICommand<AuthTokens>;
