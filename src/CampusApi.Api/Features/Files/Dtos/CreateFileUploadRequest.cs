namespace CampusApi.Api.Features.Files.Dtos;

public record CreateFileUploadRequest(
    string? FileName,
    string ContentType,
    long SizeBytes);
