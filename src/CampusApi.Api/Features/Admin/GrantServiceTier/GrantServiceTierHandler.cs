using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Admin.GrantServiceTier;

public class GrantServiceTierHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IChatNotifier chatNotifier
) : ICommandHandler<GrantServiceTierCommand, AdminServiceTierGrantResponse>
{
    private const int NoteMaxLength = 1000;

    public async Task<AdminServiceTierGrantResponse> Handle(GrantServiceTierCommand command, CancellationToken cancellationToken)
    {
        var adminUserId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();
        var note = string.IsNullOrWhiteSpace(command.Note) ? null : command.Note.Trim();

        if (!Enum.IsDefined(command.ServiceTier) || command.ServiceTier == ServiceTierEnum.Free)
        {
            throw new BadRequestException("Choose a paid service tier to grant.");
        }

        if (command.EndsAt <= now)
        {
            throw new BadRequestException("The end date must be in the future.");
        }

        if (note?.Length > NoteMaxLength)
        {
            throw new BadRequestException($"The note must be at most {NoteMaxLength} characters.");
        }

        var userExists = await dbContext.Users
            .IgnoreQueryFilters()
            .AnyAsync(x => x.Id == command.UserId && x.DeletedOn == null, cancellationToken);

        if (!userExists)
        {
            EntityNotFoundException.Throw(nameof(User), command.UserId);
        }

        var grant = new ServiceTierGrant
        {
            Id = Guid.CreateVersion7(now),
            UserId = command.UserId,
            ServiceTierId = command.ServiceTier,
            Source = ServiceTierGrantSource.Admin,
            StartsAt = now,
            EndsAt = command.EndsAt,
            GrantedByUserId = adminUserId,
            Note = note,
            CreatedAt = now
        };

        dbContext.ServiceTierGrants.Add(grant);

        dbContext.AdminActions.Add(new AdminAction
        {
            Id = Guid.CreateVersion7(now),
            AdminUserId = adminUserId,
            Type = AdminActionType.GrantServiceTier,
            TargetUserId = command.UserId,
            Note = $"{command.ServiceTier} until {(command.EndsAt is { } endsAt ? endsAt.ToString("O") : "no end")}{(note is null ? string.Empty : $": {note}")}",
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        await chatNotifier.ServiceTierChangedAsync(command.UserId);

        return await dbContext.ServiceTierGrants
            .IgnoreQueryFilters()
            .Where(x => x.Id == grant.Id)
            .Select(x => new AdminServiceTierGrantResponse
            {
                Id = x.Id,
                ServiceTier = x.ServiceTierId,
                Source = x.Source,
                StartsAt = x.StartsAt,
                EndsAt = x.EndsAt,
                RevokedAt = x.RevokedAt,
                IsActive = true,
                GrantedByUser = x.GrantedByUser == null ? null : new AdminUserResponse
                {
                    Id = x.GrantedByUser.Id,
                    DisplayName = x.GrantedByUser.DisplayName
                },
                Note = x.Note,
                CreatedAt = x.CreatedAt
            })
            .SingleAsync(cancellationToken);
    }
}
