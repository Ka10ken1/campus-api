using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.FieldsOfStudy.GetFieldsOfStudy;

public class GetFieldsOfStudyHandler(
    CampusDbContext dbContext
) : IQueryHandler<GetFieldsOfStudyQuery, List<FieldOfStudyResponse>>
{
    public async Task<List<FieldOfStudyResponse>> Handle(GetFieldsOfStudyQuery query, CancellationToken cancellationToken)
    {
        return await dbContext.FieldsOfStudy
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new FieldOfStudyResponse
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToListAsync(cancellationToken);
    }
}
