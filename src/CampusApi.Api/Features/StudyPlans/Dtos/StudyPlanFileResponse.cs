using System.Text.Json.Serialization;

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanFileResponse
{
    public required Guid Id { get; init; }
    public required string ContentType { get; init; }
    public string? FileName { get; init; }
    public required long SizeBytes { get; init; }
    public string? Url { get; init; }

    [JsonIgnore]
    public string StorageKey { get; init; } = string.Empty;
}
