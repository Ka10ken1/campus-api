using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.ConnectionRequests.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums.Connections;
using CampusApi.Messaging.Contracts;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.AcceptConnectionRequest;

public class AcceptConnectionRequestHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IConnectionNotifier connectionNotifier,
    IPublishEndpoint publishEndpoint
) : ICommandHandler<AcceptConnectionRequestCommand, Unit>
{
    public async Task<Unit> Handle(AcceptConnectionRequestCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var request = await dbContext.ConnectionRequests
            .FirstOrDefaultAsync(x => x.Id == command.RequestId && x.ReceiverUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(request, nameof(ConnectionRequest), command.RequestId);

        if (request.Status != ConnectionRequestStatusEnum.Pending)
        {
            throw new ConflictException("This connection request is no longer pending.");
        }

        request.Status = ConnectionRequestStatusEnum.Accepted;
        request.RespondedAt = timeProvider.GetUtcNow();

        await publishEndpoint.Publish(new ConnectionRequestAcceptedMessage
        {
            RequesterId = request.RequesterUserId,
            AccepterId = userId
        }, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        var accepterName = await dbContext.Users
            .Where(x => x.Id == userId)
            .Select(x => x.DisplayName)
            .SingleAsync(cancellationToken);

        await connectionNotifier.RequestAcceptedAsync(request.RequesterUserId, new ConnectionRequestEvent
        {
            RequestId = request.Id,
            UserId = userId,
            DisplayName = accepterName
        });

        return Unit.Value;
    }
}
