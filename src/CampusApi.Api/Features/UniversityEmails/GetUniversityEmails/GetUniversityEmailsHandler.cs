using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.UniversityEmails.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.UniversityEmails.GetUniversityEmails;

public class GetUniversityEmailsHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetUniversityEmailsQuery, List<UniversityEmailResponse>>
{
    public async Task<List<UniversityEmailResponse>> Handle(GetUniversityEmailsQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        return await dbContext.UniversityEmails
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Email)
            .Select(x => new UniversityEmailResponse
            {
                Id = x.Id,
                Email = x.Email,
                UniversityName = x.University!.Name,
                IsVerified = x.VerifiedAt != null
            })
            .ToListAsync(cancellationToken);
    }
}
