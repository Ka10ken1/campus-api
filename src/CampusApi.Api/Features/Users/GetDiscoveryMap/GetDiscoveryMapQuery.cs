using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Users.GetDiscoveryMap;

public record GetDiscoveryMapQuery(
    Guid? FieldOfStudyId,
    DegreeLevel? DegreeLevel,
    string? Interest,
    string? Search) : IQuery<DiscoveryMapResponse>;
