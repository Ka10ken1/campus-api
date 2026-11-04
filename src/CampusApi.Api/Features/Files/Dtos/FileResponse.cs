using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Files.Dtos;

public record FileResponse
{
    public required Guid Id { get; init; }
    public string? Url { get; init; }
    public required string ContentType { get; init; }
    public required long SizeBytes { get; init; }
    public required FileStatus Status { get; init; }
}
