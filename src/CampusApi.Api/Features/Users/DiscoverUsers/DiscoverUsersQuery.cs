using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Paging;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Users.DiscoverUsers;

public record DiscoverUsersQuery(
    DiscoveryScope Scope,
    Guid? UniversityId,
    Guid? FieldOfStudyId,
    DegreeLevel? DegreeLevel,
    string? Interest,
    string? Search,
    int Page,
    int PageSize) : IQuery<PagedResponse<UserSummaryResponse>>;
