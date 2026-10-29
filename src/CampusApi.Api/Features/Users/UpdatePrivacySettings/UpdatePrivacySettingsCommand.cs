using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Users.UpdatePrivacySettings;

public record UpdatePrivacySettingsCommand(ProfileVisibility ProfileVisibility, MessagePermission MessagePermission) : ICommand<PrivacySettingsResponse>;
