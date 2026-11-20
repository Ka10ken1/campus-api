using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Admin.UpdateServiceTierLimit;

public record UpdateServiceTierLimitCommand(ServiceTierEnum ServiceTier, FeatureEnum Feature, bool IsEnabled, long? Limit)
    : ICommand<AdminServiceTierLimitResponse>;
