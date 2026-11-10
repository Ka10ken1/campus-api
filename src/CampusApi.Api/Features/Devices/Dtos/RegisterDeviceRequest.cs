using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Devices.Dtos;

public record RegisterDeviceRequest(string Token, string InstallationId, DevicePlatform Platform);
