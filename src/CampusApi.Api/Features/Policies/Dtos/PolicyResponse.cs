using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Policies.Dtos;

public record PolicyResponse
{
    public required Guid Id { get; init; }
    public required PolicyType Type { get; init; }
    public required string Title { get; init; }
    public required string Slug { get; init; }
    public required int Version { get; init; }
    public required DateTimeOffset PublishedAt { get; init; }
}
