using CampusApi.Api.Common.ServiceTiers;
using CampusApi.Api.Features.Files.CompleteFileUpload;
using CampusApi.Api.Features.Files.CreateFileUpload;
using CampusApi.Api.Features.Files.Dtos;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
