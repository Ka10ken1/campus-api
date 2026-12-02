using CampusApi.Data.Enums.Users;


namespace CampusApi.Api.Features.Users.Dtos;

public record PrivacySettingsResponse
{
    public required ProfileVisibilityEnum ProfileVisibility { get; init; }
    public required MessagePermissionEnum MessagePermission { get; init; }
}
