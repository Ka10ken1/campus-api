using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Files.Dtos;

namespace CampusApi.Api.Features.Files.CreateFileUpload;

public record CreateFileUploadCommand(
    string? FileName,
    string ContentType,
    long SizeBytes) : ICommand<FileUploadResponse>;
