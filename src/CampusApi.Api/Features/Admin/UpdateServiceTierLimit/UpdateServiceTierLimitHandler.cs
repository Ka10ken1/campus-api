using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Common.Indexes;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Enums.Moderation;
using CampusApi.Data.Enums.ServiceTiers;
using CampusApi.Messaging.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Admin.UpdateServiceTierLimit;

public class UpdateServiceTierLimitHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IndexProvider indexProvider,
    IPublishEndpoint publishEndpoint
) : ICommandHandler<UpdateServiceTierLimitCommand, AdminServiceTierLimitResponse>
{
    public async Task<AdminServiceTierLimitResponse> Handle(UpdateServiceTierLimitCommand command, CancellationToken cancellationToken)
    {
        var adminUserId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var limit = await dbContext.ServiceTierLimits
            .Include(x => x.Feature)
            .SingleOrDefaultAsync(x => x.ServiceTierId == command.ServiceTier && x.FeatureId == command.Feature, cancellationToken);

        EntityNotFoundException.ThrowIfNull(limit, nameof(ServiceTierLimit), $"{command.ServiceTier}/{command.Feature}");

        if (limit.Feature!.Kind == FeatureKindEnum.Toggle && command.Limit is not null)
        {
            throw new BadRequestException("This feature is on or off; it doesn't take a limit.");
        }

        if (command.Limit < 0)
        {
            throw new BadRequestException("The limit can't be negative.");
        }

        var note = $"{command.ServiceTier} {command.Feature}: {Describe(limit.IsEnabled, limit.Limit)} -> {Describe(command.IsEnabled, command.Limit)}";

        limit.IsEnabled = command.IsEnabled;
        limit.Limit = command.Limit;
        limit.UpdatedAt = now;
        limit.UpdatedByUserId = adminUserId;

        dbContext.AdminActions.Add(new AdminAction
        {
            Id = Guid.CreateVersion7(now),
            AdminUserId = adminUserId,
            Type = AdminActionTypeEnum.UpdateServiceTierLimit,
            Note = note,
            CreatedAt = now
        });

        await publishEndpoint.Publish(new IndexResetMessage { Index = indexProvider.ServiceTiers.Name }, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        indexProvider.ServiceTiers.Reset();

        return await dbContext.ServiceTierLimits
            .Where(x => x.ServiceTierId == command.ServiceTier && x.FeatureId == command.Feature)
            .Select(x => new AdminServiceTierLimitResponse
            {
                ServiceTier = x.ServiceTierId,
                Feature = x.FeatureId,
                Name = x.Feature!.Name,
                Kind = x.Feature.Kind,
                Period = x.Feature.Period,
                IsEnabled = x.IsEnabled,
                Limit = x.Limit,
                UpdatedAt = x.UpdatedAt,
                UpdatedByUser = x.UpdatedByUser == null ? null : new AdminUserResponse
                {
                    Id = x.UpdatedByUser.Id,
                    DisplayName = x.UpdatedByUser.DisplayName
                }
            })
            .SingleAsync(cancellationToken);
    }

    private static string Describe(bool isEnabled, long? limit) => !isEnabled ? "off" : limit?.ToString() ?? "unlimited";
}
