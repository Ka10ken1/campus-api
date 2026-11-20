namespace CampusApi.Api.Features.Admin.Dtos;

public record UpdateServiceTierLimitRequest(bool IsEnabled, long? Limit);
