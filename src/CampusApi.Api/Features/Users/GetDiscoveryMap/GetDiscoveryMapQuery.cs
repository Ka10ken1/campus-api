using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data.Enums.Universities;

namespace CampusApi.Api.Features.Users.GetDiscoveryMap;

public record GetDiscoveryMapQuery(
    Guid? FieldOfStudyId,
    DegreeLevelEnum? DegreeLevel,
    string? Interest,
    string? Search) : IQuery<DiscoveryMapResponse>;
