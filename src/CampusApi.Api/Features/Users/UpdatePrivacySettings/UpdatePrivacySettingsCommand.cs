using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data.Enums.Users;

namespace CampusApi.Api.Features.Users.UpdatePrivacySettings;

public record UpdatePrivacySettingsCommand(ProfileVisibilityEnum ProfileVisibility, MessagePermissionEnum MessagePermission) : ICommand<PrivacySettingsResponse>;
