using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Auth.Tokens;

namespace CampusApi.Api.Features.Auth.Refresh;

public class RefreshHandler(ITokenService tokenService) : ICommandHandler<RefreshCommand, AuthTokens?>
{
    public Task<AuthTokens?> Handle(RefreshCommand command, CancellationToken cancellationToken)
        => tokenService.RefreshAsync(command.RefreshToken, cancellationToken);
}
