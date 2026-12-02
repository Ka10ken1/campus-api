using CampusApi.Api.Common.Cqrs;
using CampusApi.Data.Enums.Notifications;
using MediatR;

namespace CampusApi.Api.Features.Devices.RegisterDevice;

public record RegisterDeviceCommand(string Token, string InstallationId, DevicePlatformEnum Platform) : ICommand<Unit>;
