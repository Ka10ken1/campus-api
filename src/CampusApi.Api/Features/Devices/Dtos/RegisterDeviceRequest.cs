using CampusApi.Data.Enums.Notifications;

namespace CampusApi.Api.Features.Devices.Dtos;

public record RegisterDeviceRequest(string Token, string InstallationId, DevicePlatformEnum Platform);
