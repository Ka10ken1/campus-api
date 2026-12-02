using CampusApi.Data.Enums.Users;

namespace CampusApi.Api.Features.Users.Dtos;

public record UpdatePrivacySettingsRequest(ProfileVisibilityEnum ProfileVisibility, MessagePermissionEnum MessagePermission);
