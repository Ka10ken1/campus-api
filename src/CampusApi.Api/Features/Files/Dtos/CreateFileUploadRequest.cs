namespace CampusApi.Api.Features.Files.Dtos;

public record CreateFileUploadRequest(
    string Bucket,
    string? FileName,
    string ContentType,
    long SizeBytes,
    Guid? MediaStoreId);
