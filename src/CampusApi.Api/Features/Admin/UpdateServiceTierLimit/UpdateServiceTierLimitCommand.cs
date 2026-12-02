using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.Admin.UpdateServiceTierLimit;

public record UpdateServiceTierLimitCommand(ServiceTierEnum ServiceTier, FeatureEnum Feature, bool IsEnabled, long? Limit)
    : ICommand<AdminServiceTierLimitResponse>;
