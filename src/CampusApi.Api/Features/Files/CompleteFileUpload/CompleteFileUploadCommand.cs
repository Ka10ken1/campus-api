using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Files.Dtos;

namespace CampusApi.Api.Features.Files.CompleteFileUpload;

public record CompleteFileUploadCommand(Guid FileId) : ICommand<FileResponse>;
