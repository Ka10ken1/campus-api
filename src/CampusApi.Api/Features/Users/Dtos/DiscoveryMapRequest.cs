using CampusApi.Data.Enums.Universities;

namespace CampusApi.Api.Features.Users.Dtos;

public record DiscoveryMapRequest
{
    public Guid? FieldOfStudyId { get; init; }
    public DegreeLevelEnum? DegreeLevel { get; init; }
    public string? Interest { get; init; }
    public string? Search { get; init; }
}
