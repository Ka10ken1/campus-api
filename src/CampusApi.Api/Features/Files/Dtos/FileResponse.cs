using CampusApi.Data.Enums.Files;


namespace CampusApi.Api.Features.Files.Dtos;

public record FileResponse
{
    public required Guid Id { get; init; }
    public required string ContentType { get; init; }
    public required long SizeBytes { get; init; }
    public required FileStatusEnum Status { get; init; }
}
