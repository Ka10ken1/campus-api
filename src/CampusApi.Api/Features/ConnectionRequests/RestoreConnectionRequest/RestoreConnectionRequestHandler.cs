using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums.Connections;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.RestoreConnectionRequest;

public class RestoreConnectionRequestHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : ICommandHandler<RestoreConnectionRequestCommand, Unit>
{
    public async Task<Unit> Handle(RestoreConnectionRequestCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var request = await dbContext.ConnectionRequests
            .FirstOrDefaultAsync(x => x.Id == command.RequestId && x.ReceiverUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(request, nameof(ConnectionRequest), command.RequestId);

        if (request.Status != ConnectionRequestStatusEnum.Declined)
        {
            throw new ConflictException("This connection request wasn't declined.");
        }

        var isBlocked = await dbContext.BlockedUsers.AnyAsync(
            x => (x.UserId == userId && x.BlockedUserId == request.RequesterUserId)
                 || (x.UserId == request.RequesterUserId && x.BlockedUserId == userId),
            cancellationToken);

        if (isBlocked)
        {
            throw new ForbiddenException("You can't respond to this connection request.");
        }

        request.Status = ConnectionRequestStatusEnum.Pending;
        request.RespondedAt = null;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
