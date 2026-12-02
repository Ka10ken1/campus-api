using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.ConnectionRequests.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums.Connections;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.CancelConnectionRequest;

public class CancelConnectionRequestHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IConnectionNotifier connectionNotifier
) : ICommandHandler<CancelConnectionRequestCommand, Unit>
{
    public async Task<Unit> Handle(CancelConnectionRequestCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var request = await dbContext.ConnectionRequests
            .FirstOrDefaultAsync(x => x.Id == command.RequestId && x.RequesterUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(request, nameof(ConnectionRequest), command.RequestId);

        if (request.Status != ConnectionRequestStatusEnum.Pending)
        {
            throw new ConflictException("This connection request is no longer pending.");
        }

        request.Status = ConnectionRequestStatusEnum.Cancelled;
        request.RespondedAt = timeProvider.GetUtcNow();

        await dbContext.SaveChangesAsync(cancellationToken);

        await connectionNotifier.ConnectionChangedAsync(request.ReceiverUserId, new ConnectionChangedEvent { UserId = userId });

        return Unit.Value;
    }
}
