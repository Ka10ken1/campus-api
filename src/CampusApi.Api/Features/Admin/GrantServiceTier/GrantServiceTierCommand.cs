using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Admin.GrantServiceTier;

public record GrantServiceTierCommand(Guid UserId, ServiceTierEnum ServiceTier, DateTimeOffset? EndsAt, string? Note)
    : ICommand<AdminServiceTierGrantResponse>;
