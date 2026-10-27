using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Auth.Tokens;

namespace CampusApi.Api.Features.Auth.Refresh;

public class RefreshHandler(ITokenService tokenService) : ICommandHandler<RefreshCommand, AuthTokens>
{
    public async Task<AuthTokens> Handle(RefreshCommand command, CancellationToken cancellationToken)
    {
        return await tokenService.RefreshAsync(command.RefreshToken, cancellationToken);
    }
}
