using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Entities.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.BlockedUsers.BlockUser;

public class BlockUserHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<BlockUserCommand, Unit>
{
    public async Task<Unit> Handle(BlockUserCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (command.UserId == userId)
        {
            throw new BadRequestException("You can't block yourself.");
        }

        var userExists = await dbContext.Users.AnyAsync(x => x.Id == command.UserId, cancellationToken);

        if (!userExists)
        {
            EntityNotFoundException.Throw(nameof(User), command.UserId);
        }

        var alreadyBlocked = await dbContext.BlockedUsers
            .AnyAsync(x => x.UserId == userId && x.BlockedUserId == command.UserId, cancellationToken);

        if (alreadyBlocked)
        {
            return Unit.Value;
        }

        dbContext.BlockedUsers.Add(new BlockedUser
        {
            UserId = userId,
            BlockedUserId = command.UserId,
            CreatedAt = timeProvider.GetUtcNow()
        });

        var connectionRequests = await dbContext.ConnectionRequests
            .Where(x => (x.RequesterUserId == userId && x.ReceiverUserId == command.UserId)
                        || (x.RequesterUserId == command.UserId && x.ReceiverUserId == userId))
            .ToListAsync(cancellationToken);

        dbContext.ConnectionRequests.RemoveRange(connectionRequests);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
