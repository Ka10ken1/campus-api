using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.Admin.GrantServiceTier;

public record GrantServiceTierCommand(Guid UserId, ServiceTierEnum ServiceTier, DateTimeOffset? EndsAt, string? Note)
    : ICommand<AdminServiceTierGrantResponse>;
