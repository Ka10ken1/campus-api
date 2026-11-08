using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Push;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.ConnectionRequests.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.AcceptConnectionRequest;

public class AcceptConnectionRequestHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IConnectionNotifier connectionNotifier,
    IPushSender pushSender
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

        var accepterName = await dbContext.Users
            .Where(x => x.Id == userId)
            .Select(x => x.DisplayName)
            .SingleAsync(cancellationToken);

        pushSender.Enqueue(
            [request.RequesterId],
            new PushMessage(
                PushChannels.Connections,
                "Connection accepted",
                $"{accepterName} accepted your connection request",
                new Dictionary<string, string> { ["type"] = "connection_accepted", ["userId"] = userId.ToString() }));

        return Unit.Value;
    }
}
