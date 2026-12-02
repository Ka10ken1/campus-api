using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Api.Features.Admin.Dtos;

public record AdminServiceTierGrantResponse
{
    public required Guid Id { get; init; }
    public required ServiceTierEnum ServiceTier { get; init; }
    public required ServiceTierGrantSourceEnum Source { get; init; }
    public required DateTimeOffset StartsAt { get; init; }
    public DateTimeOffset? EndsAt { get; init; }
    public DateTimeOffset? RevokedAt { get; init; }
    public required bool IsActive { get; init; }
    public AdminUserResponse? GrantedByUser { get; init; }
    public AdminUserResponse? RevokedByUser { get; init; }
    public string? Note { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}
