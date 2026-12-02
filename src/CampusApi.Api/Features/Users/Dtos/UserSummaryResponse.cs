using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Enums.Universities;

namespace CampusApi.Api.Features.Users.Dtos;

public record UserSummaryResponse
{
    public required Guid Id { get; init; }
    public required string DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public required UniversityResponse University { get; init; }
    public required FieldOfStudyResponse FieldOfStudy { get; init; }
    public required DegreeLevelEnum DegreeLevel { get; init; }
    public required List<string> SharedInterests { get; init; }
    public required int MatchScore { get; init; }
    public required List<MatchReason> MatchReasons { get; init; }
}
