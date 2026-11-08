using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Devices.UnregisterDevice;

public class UnregisterDeviceHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : ICommandHandler<UnregisterDeviceCommand, Unit>
{
    public async Task<Unit> Handle(UnregisterDeviceCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        await dbContext.DeviceTokens
            .Where(x => x.UserId == userId && x.Token == command.Token)
            .ExecuteDeleteAsync(cancellationToken);

        return Unit.Value;
    }
}
