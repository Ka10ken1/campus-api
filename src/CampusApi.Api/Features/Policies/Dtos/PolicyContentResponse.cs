using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Policies.Dtos;

public record PolicyContentResponse
{
    public required PolicyType Type { get; init; }
    public required string Title { get; init; }
    public required int Version { get; init; }
    public required DateTimeOffset PublishedAt { get; init; }
    public required string Content { get; init; }
}
