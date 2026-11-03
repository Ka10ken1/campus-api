using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Paging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace CampusApi.Api.Features.Users.DiscoverUsers;

public class DiscoverUsersHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<DiscoverUsersQuery, PagedResponse<UserSummaryResponse>>
{
    private const int MaxPageSize = 50;

    private const int FieldOfStudyPoints = 40;
    private const int DegreeLevelPoints = 15;
    private const int SameStartYearPoints = 15;
    private const int SimilarStartYearPoints = 7;
    private const int SameUniversityPoints = 10;
    private const int NearbyUniversityPoints = 10;
    private const int InterestPoints = 5;
    private const int MaxInterestPoints = 20;
    private const double NearbyMeters = 5000;

    public async Task<PagedResponse<UserSummaryResponse>> Handle(DiscoverUsersQuery query, CancellationToken cancellationToken)
    {
        if (query.Page < 1)
        {
            throw new BadRequestException("Page must be at least 1.");
        }

        if (query.PageSize is < 1 or > MaxPageSize)
        {
            throw new BadRequestException($"Page size must be between 1 and {MaxPageSize}.");
        }

        var viewerId = currentUser.UserId;

        var viewer = await dbContext.Users
            .Where(x => x.Id == viewerId)
            .Select(x => new
            {
                x.Interests,
                Enrollment = x.Enrollments
                    .Where(e => e.EndedAt == null)
                    .Select(e => new
                    {
                        e.UniversityId,
                        e.FieldOfStudyId,
                        e.DegreeLevel,
                        e.StartYear,
                        e.University!.Location
                    })
                    .FirstOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(viewer, nameof(User), viewerId);

        var hasEnrollment = viewer.Enrollment is not null;
        var viewerUniversityId = viewer.Enrollment?.UniversityId;
        var viewerFieldOfStudyId = viewer.Enrollment?.FieldOfStudyId;
        var viewerDegreeLevel = viewer.Enrollment?.DegreeLevel ?? DegreeLevel.Bachelor;
        var viewerStartYear = viewer.Enrollment?.StartYear ?? 0;
        Point? viewerLocation = viewer.Enrollment?.Location;
        var viewerInterests = viewer.Interests.Select(x => x.ToLowerInvariant()).ToList();

        var enrollments = dbContext.Enrollments
            .Where(x => x.EndedAt == null
                && x.UserId != viewerId
                && !x.User!.IsDeactivated
                && !dbContext.BlockedUsers.Any(b => (b.UserId == viewerId && b.BlockedUserId == x.UserId)
                    || (b.UserId == x.UserId && b.BlockedUserId == viewerId))
                && (x.User.ProfileVisibility == ProfileVisibility.Everyone
                    || (x.User.ProfileVisibility == ProfileVisibility.SameUniversity && x.UniversityId == viewerUniversityId)));

        if (query.UniversityId is not null)
        {
            enrollments = enrollments.Where(x => x.UniversityId == query.UniversityId);
        }

        if (query.FieldOfStudyId is not null)
        {
            enrollments = enrollments.Where(x => x.FieldOfStudyId == query.FieldOfStudyId);
        }

        if (query.DegreeLevel is not null)
        {
            enrollments = enrollments.Where(x => x.DegreeLevel == query.DegreeLevel);
        }

        if (!string.IsNullOrWhiteSpace(query.Interest))
        {
            var interest = query.Interest.Trim().ToLowerInvariant();

            enrollments = enrollments.Where(x => x.User!.Interests.Any(i => i.ToLower() == interest));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();

            enrollments = enrollments.Where(x => x.User!.DisplayName.ToLower().Contains(search));
        }

        var rows = await enrollments
            .Select(x => new
            {
                x.UserId,
                x.User!.DisplayName,
                x.User.AvatarUrl,
                x.User.Interests,
                x.User.CreatedAt,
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
                x.DegreeLevel,
                x.StartYear,
                SameUniversity = x.UniversityId == viewerUniversityId,
                SameFieldOfStudy = hasEnrollment && x.FieldOfStudyId == viewerFieldOfStudyId,
                SameDegreeLevel = hasEnrollment && x.DegreeLevel == viewerDegreeLevel,
                SameStartYear = hasEnrollment && x.StartYear == viewerStartYear,
                SimilarStartYear = hasEnrollment
                    && (x.StartYear == viewerStartYear + 1 || x.StartYear == viewerStartYear - 1),
                DistanceMeters = viewerLocation == null
                    ? (double?)null
                    : x.University.Location.Distance(viewerLocation),
                SharedInterestCount = x.User.Interests.Count(i => viewerInterests.Contains(i.ToLower()))
            })
            .Select(x => new
            {
                Row = x,
                Score = (x.SameFieldOfStudy ? FieldOfStudyPoints : 0)
                    + (x.SameDegreeLevel ? DegreeLevelPoints : 0)
                    + (x.SameStartYear ? SameStartYearPoints : x.SimilarStartYear ? SimilarStartYearPoints : 0)
                    + (x.SameUniversity ? SameUniversityPoints : 0)
                    + (!x.SameUniversity && x.DistanceMeters <= NearbyMeters ? NearbyUniversityPoints : 0)
                    + Math.Min(x.SharedInterestCount * InterestPoints, MaxInterestPoints)
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Row.CreatedAt)
            .ThenBy(x => x.Row.UserId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize + 1)
            .ToListAsync(cancellationToken);

        var items = rows
            .Take(query.PageSize)
            .Select(x =>
            {
                var row = x.Row;
                var reasons = new List<MatchReason>();

                if (row.SameFieldOfStudy)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SameFieldOfStudy, Value = row.FieldOfStudy.Name });
                }

                if (row.SameDegreeLevel)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SameDegreeLevel, Value = row.DegreeLevel.ToString() });
                }

                if (row.SameStartYear)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SameStartYear, Value = row.StartYear.ToString() });
                }
                else if (row.SimilarStartYear)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SimilarStartYear, Value = row.StartYear.ToString() });
                }

                if (row.SameUniversity)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SameUniversity, Value = row.University.Name });
                }
                else if (row.DistanceMeters <= NearbyMeters)
                {
                    var kilometers = Math.Max(1, (int)Math.Round(row.DistanceMeters!.Value / 1000));

                    reasons.Add(new MatchReason { Code = MatchReasonCode.NearbyUniversity, Value = kilometers.ToString() });
                }

                if (row.SharedInterestCount > 0)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SharedInterests, Value = row.SharedInterestCount.ToString() });
                }

                return new UserSummaryResponse
                {
                    Id = row.UserId,
                    DisplayName = row.DisplayName,
                    AvatarUrl = row.AvatarUrl,
                    University = row.University,
                    FieldOfStudy = row.FieldOfStudy,
                    DegreeLevel = row.DegreeLevel,
                    SharedInterests = row.Interests
                        .Where(i => viewerInterests.Contains(i.ToLowerInvariant()))
                        .ToList(),
                    MatchScore = x.Score,
                    MatchReasons = reasons
                };
            })
            .ToList();

        return new PagedResponse<UserSummaryResponse>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            HasMore = rows.Count > query.PageSize
        };
    }
}
