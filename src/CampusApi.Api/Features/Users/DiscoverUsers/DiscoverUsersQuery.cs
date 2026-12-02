using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Paging;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data.Enums.Universities;

namespace CampusApi.Api.Features.Users.DiscoverUsers;

public record DiscoverUsersQuery(
    DiscoveryScope Scope,
    Guid? UniversityId,
    Guid? FieldOfStudyId,
    DegreeLevelEnum? DegreeLevel,
    string? Interest,
    string? Search,
    int Page,
    int PageSize) : IQuery<PagedResponse<UserSummaryResponse>>;
