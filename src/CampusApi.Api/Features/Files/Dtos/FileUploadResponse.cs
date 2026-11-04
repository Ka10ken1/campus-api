namespace CampusApi.Api.Features.Files.Dtos;

public record FileUploadResponse
{
    public required Guid FileId { get; init; }
    public required Guid MediaStoreId { get; init; }
    public required string UploadUrl { get; init; }
    public required string ContentType { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
