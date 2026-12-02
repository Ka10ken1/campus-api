using CampusApi.Data.Enums.Universities;

namespace CampusApi.Api.Features.Users.Dtos;

public record DiscoverUsersRequest
{
    public Guid? UniversityId { get; init; }
    public Guid? FieldOfStudyId { get; init; }
    public DegreeLevelEnum? DegreeLevel { get; init; }
    public string? Interest { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
