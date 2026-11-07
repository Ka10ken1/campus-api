using CampusApi.Api.Common.Messaging;
using CampusApi.Data.Entities.Auth;
using MediatR;

namespace CampusApi.Api.Features.Auth.Logout;

public record LogoutCommand(string RefreshToken) : ICommand<Unit>;
