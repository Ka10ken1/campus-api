using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Enums.Connections;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.DeclineConnectionRequest;

public class DeclineConnectionRequestHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<DeclineConnectionRequestCommand, Unit>
{
    public async Task<Unit> Handle(DeclineConnectionRequestCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var request = await dbContext.ConnectionRequests
            .FirstOrDefaultAsync(x => x.Id == command.RequestId && x.ReceiverUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(request, nameof(ConnectionRequest), command.RequestId);

        if (request.Status != ConnectionRequestStatusEnum.Pending)
        {
            throw new ConflictException("This connection request is no longer pending.");
        }

        request.Status = ConnectionRequestStatusEnum.Declined;
        request.RespondedAt = timeProvider.GetUtcNow();

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
