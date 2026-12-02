using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Devices.UnregisterDevice;

public record UnregisterDeviceCommand(string Token) : ICommand<Unit>;
