using CampusApi.Api.Common.Messaging;
using CampusApi.Data.Enums;
using MediatR;

namespace CampusApi.Api.Features.Devices.RegisterDevice;

public record RegisterDeviceCommand(string Token, string InstallationId, DevicePlatform Platform) : ICommand<Unit>;
