using System.Text.RegularExpressions;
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

public partial class RegisterDeviceHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<RegisterDeviceCommand, Unit>
{
    private const int TokenMaxLength = 512;

    [GeneratedRegex("^[A-Za-z0-9-]{32,64}$")]
    private static partial Regex InstallationIdPattern();

    public async Task<Unit> Handle(RegisterDeviceCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var token = command.Token?.Trim();
        var installationId = command.InstallationId?.Trim();

        if (string.IsNullOrEmpty(token) || token.Length > TokenMaxLength)
        {
            throw new BadRequestException("Invalid device token.");
        }

        if (string.IsNullOrEmpty(installationId) || !InstallationIdPattern().IsMatch(installationId))
        {
            throw new BadRequestException("Invalid installation id.");
        }

        if (!Enum.IsDefined(command.Platform))
        {
            throw new BadRequestException("Invalid platform.");
        }

        var now = timeProvider.GetUtcNow();

        var device = await FindDeviceOfInstallationAsync(installationId, cancellationToken)
            ?? await FindDeviceWithoutInstallationAsync(token, cancellationToken);

        if (device is null)
        {
            if (await dbContext.DeviceTokens.AnyAsync(x => x.Token == token, cancellationToken))
            {
                throw new ConflictException("This device token is already registered.");
            }

            device = new DeviceToken
            {
                Id = Guid.CreateVersion7(now),
                Token = token,
                CreatedAt = now
            };

            dbContext.DeviceTokens.Add(device);
        }
        else if (device.UserId != userId && device.Token != token)
        {
            throw new ConflictException("This device is registered to another account.");
        }

        device.UserId = userId;
        device.Token = token;
        device.InstallationId = installationId;
        device.Platform = command.Platform;
        device.UpdatedAt = now;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            throw new ConflictException("This device token is already registered.");
        }

        return Unit.Value;
    }

    private Task<DeviceToken?> FindDeviceOfInstallationAsync(string installationId, CancellationToken cancellationToken)
    {
        return dbContext.DeviceTokens.FirstOrDefaultAsync(x => x.InstallationId == installationId, cancellationToken);
    }

    private Task<DeviceToken?> FindDeviceWithoutInstallationAsync(string token, CancellationToken cancellationToken)
    {
        return dbContext.DeviceTokens.FirstOrDefaultAsync(x => x.Token == token && x.InstallationId == null, cancellationToken);
    }
}
