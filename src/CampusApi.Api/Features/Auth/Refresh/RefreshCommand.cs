using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Auth.Tokens;
using CampusApi.Data.Entities.Auth;

namespace CampusApi.Api.Features.Auth.Refresh;

public record RefreshCommand(string RefreshToken) : ICommand<AuthTokens>;
