using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.ConnectionRequests.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums;
using CampusApi.Messaging;
using CampusApi.Messaging.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.AcceptConnectionRequest;

public class AcceptConnectionRequestHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IConnectionNotifier connectionNotifier,
    IEventPublisher eventPublisher
) : ICommandHandler<AcceptConnectionRequestCommand, Unit>
{
    public async Task<Unit> Handle(AcceptConnectionRequestCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var request = await dbContext.ConnectionRequests
            .FirstOrDefaultAsync(x => x.Id == command.RequestId && x.ReceiverId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(request, nameof(ConnectionRequest), command.RequestId);

        if (request.Status != ConnectionRequestStatus.Pending)
        {
            throw new ConflictException("This connection request is no longer pending.");
        }

        request.Status = ConnectionRequestStatus.Accepted;
        request.RespondedAt = timeProvider.GetUtcNow();

        await dbContext.SaveChangesAsync(cancellationToken);

        await connectionNotifier.RequestAcceptedAsync(request.RequesterId, new ConnectionRequestEvent
        {
            RequestId = request.Id,
            UserId = userId
        });

        await eventPublisher.PublishAsync(new ConnectionRequestAccepted
        {
            RequesterId = request.RequesterId,
            AccepterId = userId
        });

        return Unit.Value;
    }
}
