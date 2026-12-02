using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.ConnectionRequests.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Connections;
using CampusApi.Messaging.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.SendConnectionRequest;

public class SendConnectionRequestHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IConnectionNotifier connectionNotifier,
    IPublishEndpoint publishEndpoint
) : ICommandHandler<SendConnectionRequestCommand, Guid>
{
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromDays(7);

    public async Task<Guid> Handle(SendConnectionRequestCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var receiverId = command.ReceiverId;
        var now = timeProvider.GetUtcNow();

        if (receiverId == userId)
        {
            throw new BadRequestException("You can't send a connection request to yourself.");
        }

        var receiverExists = await dbContext.Users.AnyAsync(x => x.Id == receiverId, cancellationToken);

        if (!receiverExists)
        {
            EntityNotFoundException.Throw(nameof(User), receiverId);
        }

        var isBlocked = await dbContext.BlockedUsers.AnyAsync(
            x => (x.UserId == userId && x.BlockedUserId == receiverId)
                 || (x.UserId == receiverId && x.BlockedUserId == userId),
            cancellationToken);

        if (isBlocked)
        {
            throw new ForbiddenException("You can't send a connection request to this user.");
        }

        var existing = await dbContext.ConnectionRequests
            .Where(x => (x.RequesterUserId == userId && x.ReceiverUserId == receiverId)
                        || (x.RequesterUserId == receiverId && x.ReceiverUserId == userId))
            .ToListAsync(cancellationToken);

        var incoming = existing.FirstOrDefault(x => x.RequesterUserId == receiverId);
        var outgoing = existing.FirstOrDefault(x => x.RequesterUserId == userId);

        if (incoming?.Status == ConnectionRequestStatusEnum.Accepted || outgoing?.Status == ConnectionRequestStatusEnum.Accepted)
        {
            throw new ConflictException("You are already connected with this user.");
        }

        if (incoming?.Status == ConnectionRequestStatusEnum.Pending)
        {
            throw new ConflictException("This user has already sent you a connection request.");
        }

        if (outgoing is not null)
        {
            if (outgoing.Status == ConnectionRequestStatusEnum.Pending)
            {
                throw new ConflictException("A connection request to this user is already pending.");
            }

            if (outgoing.Status == ConnectionRequestStatusEnum.Declined && outgoing.RespondedAt + ResendCooldown > now)
            {
                throw new ConflictException("You can't send another request to this user yet.");
            }

            outgoing.Status = ConnectionRequestStatusEnum.Pending;
            outgoing.CreatedAt = now;
            outgoing.RespondedAt = null;

            await PublishRequestSentAsync(userId, receiverId, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            await NotifyAsync(outgoing.Id, userId, receiverId, cancellationToken);

            return outgoing.Id;
        }

        var request = new ConnectionRequest
        {
            Id = Guid.NewGuid(),
            RequesterUserId = userId,
            ReceiverUserId = receiverId,
            Status = ConnectionRequestStatusEnum.Pending,
            CreatedAt = now
        };

        dbContext.ConnectionRequests.Add(request);

        await PublishRequestSentAsync(userId, receiverId, cancellationToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            throw new ConflictException("A connection request between you and this user already exists.");
        }

        await NotifyAsync(request.Id, userId, receiverId, cancellationToken);

        return request.Id;
    }

    private async Task NotifyAsync(Guid requestId, Guid requesterId, Guid receiverId, CancellationToken cancellationToken)
    {
        var requesterName = await dbContext.Users
            .Where(x => x.Id == requesterId)
            .Select(x => x.DisplayName)
            .SingleAsync(cancellationToken);

        await connectionNotifier.RequestReceivedAsync(receiverId, new ConnectionRequestEvent
        {
            RequestId = requestId,
            UserId = requesterId,
            DisplayName = requesterName
        });
    }

    private Task PublishRequestSentAsync(Guid requesterId, Guid receiverId, CancellationToken cancellationToken)
    {
        return publishEndpoint.Publish(new ConnectionRequestSentMessage
        {
            RequesterId = requesterId,
            ReceiverId = receiverId
        }, cancellationToken);
    }
}
