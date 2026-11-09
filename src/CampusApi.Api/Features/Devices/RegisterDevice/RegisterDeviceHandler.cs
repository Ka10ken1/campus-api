using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Notifications;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Devices.RegisterDevice;

public class RegisterDeviceHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<RegisterDeviceCommand, Unit>
{
    private const int TokenMaxLength = 512;

    public async Task<Unit> Handle(RegisterDeviceCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var token = command.Token?.Trim();

        if (string.IsNullOrEmpty(token) || token.Length > TokenMaxLength)
        {
            throw new BadRequestException("Invalid device token.");
        }

        if (!Enum.IsDefined(command.Platform))
        {
            throw new BadRequestException("Invalid platform.");
        }

        var now = timeProvider.GetUtcNow();

        // A token belongs to one device, so signing in as someone else on it moves it to them.
        var updated = await dbContext.DeviceTokens
            .Where(x => x.Token == token)
            .ExecuteUpdateAsync(x => x
                .SetProperty(d => d.UserId, userId)
                .SetProperty(d => d.Platform, command.Platform)
                .SetProperty(d => d.UpdatedAt, now), cancellationToken);

        if (updated > 0)
        {
            return Unit.Value;
        }

        dbContext.DeviceTokens.Add(new DeviceToken
        {
            Id = Guid.CreateVersion7(now),
            UserId = userId,
            Token = token,
            Platform = command.Platform,
            CreatedAt = now,
            UpdatedAt = now
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            // The same token registered concurrently, which is as good as done.
        }

        return Unit.Value;
    }
}
