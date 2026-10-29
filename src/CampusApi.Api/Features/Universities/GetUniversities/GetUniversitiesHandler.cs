using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Universities.GetUniversities;

public class GetUniversitiesHandler(
    CampusDbContext dbContext
) : IQueryHandler<GetUniversitiesQuery, List<UniversityDetailsResponse>>
{
    public async Task<List<UniversityDetailsResponse>> Handle(GetUniversitiesQuery query, CancellationToken cancellationToken)
    {
        return await dbContext.Universities
            .Where(x => x.IsActive)
            .OrderBy(x => x.Country)
            .ThenBy(x => x.City)
            .ThenBy(x => x.Name)
            .Select(x => new UniversityDetailsResponse
            {
                Id = x.Id,
                Name = x.Name,
                Country = x.Country,
                City = x.City
            })
            .ToListAsync(cancellationToken);
    }
}
