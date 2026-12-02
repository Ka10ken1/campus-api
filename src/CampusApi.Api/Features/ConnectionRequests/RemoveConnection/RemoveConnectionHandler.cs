using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.ConnectionRequests.Realtime;
using CampusApi.Data;
using CampusApi.Data.Enums.Connections;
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
            .Where(x => x.Status == ConnectionRequestStatusEnum.Accepted
                        && ((x.RequesterUserId == userId && x.ReceiverUserId == command.UserId)
                            || (x.RequesterUserId == command.UserId && x.ReceiverUserId == userId)))
            .ExecuteDeleteAsync(cancellationToken);

        if (removed > 0)
        {
            await connectionNotifier.ConnectionChangedAsync(command.UserId, new ConnectionChangedEvent { UserId = userId });
        }

        return Unit.Value;
    }
}
