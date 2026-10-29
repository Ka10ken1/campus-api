using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.BlockedUsers.UnblockUser;

public class UnblockUserHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : ICommandHandler<UnblockUserCommand, Unit>
{
    public async Task<Unit> Handle(UnblockUserCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        await dbContext.BlockedUsers
            .Where(x => x.UserId == userId && x.BlockedUserId == command.UserId)
            .ExecuteDeleteAsync(cancellationToken);

        return Unit.Value;
    }
}
