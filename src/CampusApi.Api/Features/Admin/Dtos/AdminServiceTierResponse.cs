using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Api.Features.Admin.Dtos;

public record AdminServiceTierResponse
{
    public required ServiceTierEnum Id { get; init; }
    public required string Name { get; init; }
    public required List<AdminServiceTierLimitResponse> Limits { get; init; }
}
