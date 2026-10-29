using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Users.Dtos;

public record PrivacySettingsResponse
{
    public required ProfileVisibility ProfileVisibility { get; init; }
    public required MessagePermission MessagePermission { get; init; }
}
