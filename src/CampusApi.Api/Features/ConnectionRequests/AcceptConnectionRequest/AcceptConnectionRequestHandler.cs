using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.AcceptConnectionRequest;

public class AcceptConnectionRequestHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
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

        return Unit.Value;
    }
}
