using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.UpdatePrivacySettings;

public class UpdatePrivacySettingsHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : ICommandHandler<UpdatePrivacySettingsCommand, PrivacySettingsResponse>
{
    public async Task<PrivacySettingsResponse> Handle(UpdatePrivacySettingsCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (!Enum.IsDefined(command.ProfileVisibility))
        {
            throw new BadRequestException("Invalid profile visibility.");
        }

        if (!Enum.IsDefined(command.MessagePermission))
        {
            throw new BadRequestException("Invalid message permission.");
        }

        var user = await dbContext.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), userId);

        user.ProfileVisibility = command.ProfileVisibility;
        user.MessagePermission = command.MessagePermission;

        await dbContext.SaveChangesAsync(cancellationToken);

        return new PrivacySettingsResponse
        {
            ProfileVisibility = user.ProfileVisibility,
            MessagePermission = user.MessagePermission
        };
    }
}
