using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;
using CampusApi.Data.Enums.ServiceTiers;
using CampusApi.Api.Features.Users.Shared;

namespace CampusApi.Api.Features.Users.GetDiscoveryMap;

public class GetDiscoveryMapHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IServiceTierLimits serviceTierLimits
) : IQueryHandler<GetDiscoveryMapQuery, DiscoveryMapResponse>
{
    public async Task<DiscoveryMapResponse> Handle(GetDiscoveryMapQuery query, CancellationToken cancellationToken)
    {
        var viewerId = currentUser.UserId;

        var allUniversities = (await serviceTierLimits.GetLimitAsync(viewerId, FeatureEnum.CrossUniversityDiscovery, cancellationToken)).IsEnabled;

        var home = await dbContext.Enrollments
            .Where(x => x.UserId == viewerId && x.EndedAt == null)
            .Select(x => new { x.UniversityId, x.University!.Location })
            .FirstOrDefaultAsync(cancellationToken);

        if (home is null)
        {
            return new DiscoveryMapResponse
            {
                NearbyRadiusMeters = DiscoverableStudents.NearbyMeters,
                AllUniversities = allUniversities,
                Universities = []
            };
        }

        var counts = await DiscoverableStudents.For(dbContext, viewerId, home.UniversityId)
            .Matching(query.FieldOfStudyId, query.DegreeLevel, query.Interest, query.Search)
            .GroupBy(x => x.UniversityId)
            .Select(x => new { UniversityId = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.UniversityId, x => x.Count, cancellationToken);

        var universityIds = counts.Keys.ToList();
        var homeLocation = home.Location;

        var universities = await dbContext.Universities
            .Where(x => x.IsActive && (x.Id == home.UniversityId || universityIds.Contains(x.Id)))
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Location,
                DistanceMeters = x.Location.Distance(homeLocation)
            })
            .ToListAsync(cancellationToken);

        return new DiscoveryMapResponse
        {
            HomeUniversityId = home.UniversityId,
            NearbyRadiusMeters = DiscoverableStudents.NearbyMeters,
            AllUniversities = allUniversities,
            Universities = universities
                .OrderBy(x => x.DistanceMeters)
                .Select(x => new DiscoveryMapUniversityResponse
                {
                    Id = x.Id,
                    Name = x.Name,
                    Latitude = x.Location.Y,
                    Longitude = x.Location.X,
                    DistanceMeters = x.DistanceMeters,
                    StudentCount = counts.GetValueOrDefault(x.Id),
                    IsInScope = allUniversities
                        || x.Id == home.UniversityId
                        || x.DistanceMeters <= DiscoverableStudents.NearbyMeters
                })
                .ToList()
        };
    }
}
