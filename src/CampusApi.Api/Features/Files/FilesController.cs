using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Api.Features.Files.CompleteFileUpload;
using CampusApi.Api.Features.Files.CreateFileUpload;
using CampusApi.Api.Features.Files.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.Files;

[Authorize]
[ApiController]
[Route("files")]
public class FilesController(
    ISender sender
) : ControllerBase
{
    [HttpPost]
    [ServiceTierLimit(FeatureEnum.UploadMaxSize, nameof(CreateFileUploadRequest.SizeBytes))]
    public async Task<ActionResult<FileUploadResponse>> CreateFileUpload(CreateFileUploadRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateFileUploadCommand(request.FileName, request.ContentType, request.SizeBytes);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult<FileResponse>> CompleteFileUpload(Guid id, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new CompleteFileUploadCommand(id), cancellationToken);

        return Ok(response);
    }
}
