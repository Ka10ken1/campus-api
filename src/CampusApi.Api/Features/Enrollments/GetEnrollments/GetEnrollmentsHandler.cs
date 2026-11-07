using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Enrollments.Dtos;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Universities;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Enrollments.GetEnrollments;

public class GetEnrollmentsHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetEnrollmentsQuery, List<EnrollmentResponse>>
{
    public async Task<List<EnrollmentResponse>> Handle(GetEnrollmentsQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        return await dbContext.Enrollments
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.StartYear)
            .Select(x => new EnrollmentResponse
            {
                Id = x.Id,
                University = new UniversityResponse
                {
                    Id = x.UniversityId,
                    Name = x.University!.Name
                },
                FieldOfStudy = new FieldOfStudyResponse
                {
                    Id = x.FieldOfStudyId,
                    Name = x.FieldOfStudy!.Name
                },
                DegreeLevel = x.DegreeLevel,
                StartYear = x.StartYear,
                ExpectedGraduationYear = x.ExpectedGraduationYear,
                EndedAt = x.EndedAt
            })
            .ToListAsync(cancellationToken);
    }
}
