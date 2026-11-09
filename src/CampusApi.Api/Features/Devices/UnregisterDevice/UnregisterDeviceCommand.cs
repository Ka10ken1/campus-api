using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Devices.UnregisterDevice;

public record UnregisterDeviceCommand(string Token) : ICommand<Unit>;
