using CampusApi.Api.Features.Devices.Dtos;
using CampusApi.Api.Features.Devices.RegisterDevice;
using CampusApi.Api.Features.Devices.UnregisterDevice;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.Devices;

[Authorize]
[ApiController]
[Route("devices")]
public class DevicesController(
    ISender sender
) : ControllerBase
{
    [HttpPut]
    public async Task<IActionResult> RegisterDevice(RegisterDeviceRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RegisterDeviceCommand(request.Token, request.InstallationId, request.Platform), cancellationToken);

        return NoContent();
    }

    [HttpPost("unregister")]
    public async Task<IActionResult> UnregisterDevice(UnregisterDeviceRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UnregisterDeviceCommand(request.Token), cancellationToken);

        return NoContent();
    }
}
