using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Files.Dtos;

namespace CampusApi.Api.Features.Files.CreateFileUpload;

public record CreateFileUploadCommand(
    string Bucket,
    string? FileName,
    string ContentType,
    long SizeBytes,
    Guid? MediaStoreId) : ICommand<FileUploadResponse>;
