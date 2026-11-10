using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.ConnectionRequests.Realtime;
using CampusApi.Data;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.RemoveConnection;

public class RemoveConnectionHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IConnectionNotifier connectionNotifier
) : ICommandHandler<RemoveConnectionCommand, Unit>
{
    public async Task<Unit> Handle(RemoveConnectionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var removed = await dbContext.ConnectionRequests
            .Where(x => x.Status == ConnectionRequestStatus.Accepted
                        && ((x.RequesterId == userId && x.ReceiverId == command.UserId)
                            || (x.RequesterId == command.UserId && x.ReceiverId == userId)))
            .ExecuteDeleteAsync(cancellationToken);

        if (removed > 0)
        {
            await connectionNotifier.ConnectionChangedAsync(command.UserId, new ConnectionChangedEvent { UserId = userId });
        }

        return Unit.Value;
    }
}
