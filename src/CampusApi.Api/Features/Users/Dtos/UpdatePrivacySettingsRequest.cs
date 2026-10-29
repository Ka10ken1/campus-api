using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Users.Dtos;

public record UpdatePrivacySettingsRequest(ProfileVisibility ProfileVisibility, MessagePermission MessagePermission);
