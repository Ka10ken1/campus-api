using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Files.Dtos;

namespace CampusApi.Api.Features.Files.CompleteFileUpload;

public record CompleteFileUploadCommand(Guid FileId) : ICommand<FileResponse>;
