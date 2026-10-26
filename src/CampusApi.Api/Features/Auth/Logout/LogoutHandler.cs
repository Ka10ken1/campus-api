using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Auth.Tokens;
using MediatR;

namespace CampusApi.Api.Features.Auth.Logout;

public class LogoutHandler(ITokenService tokenService) : ICommandHandler<LogoutCommand, Unit>
{
    public async Task<Unit> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        await tokenService.RevokeAsync(command.RefreshToken, cancellationToken);

        return Unit.Value;
    }
}
