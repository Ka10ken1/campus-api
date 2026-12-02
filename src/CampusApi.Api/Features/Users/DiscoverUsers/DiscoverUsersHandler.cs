using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Paging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Universities;
using CampusApi.Data.Enums.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NetTopologySuite.Geometries;
using CampusApi.Api.Features.Users.Shared;

namespace CampusApi.Api.Features.Users.DiscoverUsers;

public class DiscoverUsersHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IMemoryCache cache
) : IQueryHandler<DiscoverUsersQuery, PagedResponse<UserSummaryResponse>>
{
    private const int MaxPageSize = 50;
    private const int MaxRankedUsers = 500;

    private static readonly TimeSpan RankingLifetime = TimeSpan.FromMinutes(10);

    private const int FieldOfStudyPoints = 40;
    private const int DegreeLevelPoints = 15;
    private const int SameStartYearPoints = 15;
    private const int SimilarStartYearPoints = 7;
    private const int SameUniversityPoints = 10;
    private const int NearbyUniversityPoints = 10;
    private const int InterestPoints = 5;
    private const int MaxInterestPoints = 20;
    private const int TheyTeachPoints = 15;
    private const int MaxTheyTeachPoints = 30;
    private const int YouTeachPoints = 10;
    private const int MaxYouTeachPoints = 20;
    private const int SkillSwapPoints = 15;

    private record ViewerProfile(
        Guid Id,
        Guid? UniversityId,
        Guid? FieldOfStudyId,
        DegreeLevelEnum DegreeLevel,
        int StartYear,
        Point? Location,
        List<string> Interests,
        List<Guid> TeachSkillIds,
        List<Guid> LearnSkillIds)
    {
        public bool HasEnrollment => UniversityId is not null;
    }

    private readonly record struct RankedUser(Guid UserId, int Score);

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

        var viewer = await GetViewerAsync(cancellationToken);

        if (query.Scope == DiscoveryScope.Nearby && !viewer.HasEnrollment)
        {
            return Empty(query);
        }

        var ranking = await GetRankingAsync(query, viewer, cancellationToken);

        var page = ranking
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        if (page.Count == 0)
        {
            return Empty(query);
        }

        return new PagedResponse<UserSummaryResponse>
        {
            Items = await GetPageItemsAsync(page, viewer, cancellationToken),
            Page = query.Page,
            PageSize = query.PageSize,
            HasMore = ranking.Count > query.Page * query.PageSize
        };
    }

    private async Task<ViewerProfile> GetViewerAsync(CancellationToken cancellationToken)
    {
        var viewerId = currentUser.UserId;

        var viewer = await dbContext.Users
            .Where(x => x.Id == viewerId)
            .Select(x => new
            {
                x.Interests,
                TeachSkillIds = x.Skills.Where(s => s.Kind == SkillKindEnum.Teach).Select(s => s.SkillId).ToList(),
                LearnSkillIds = x.Skills.Where(s => s.Kind == SkillKindEnum.Learn).Select(s => s.SkillId).ToList(),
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

        return new ViewerProfile(
            viewerId,
            viewer.Enrollment?.UniversityId,
            viewer.Enrollment?.FieldOfStudyId,
            viewer.Enrollment?.DegreeLevel ?? DegreeLevelEnum.Bachelor,
            viewer.Enrollment?.StartYear ?? 0,
            viewer.Enrollment?.Location,
            viewer.Interests.Select(x => x.ToLowerInvariant()).ToList(),
            viewer.TeachSkillIds,
            viewer.LearnSkillIds);
    }

    // The first page ranks every match once; later pages read that ranking, so paging doesn't rescore everyone.
    private async Task<List<RankedUser>> GetRankingAsync(DiscoverUsersQuery query, ViewerProfile viewer, CancellationToken cancellationToken)
    {
        var key = string.Join('|',
            "discover",
            viewer.Id,
            query.Scope,
            query.UniversityId,
            query.FieldOfStudyId,
            query.DegreeLevel,
            query.Interest?.Trim().ToLowerInvariant(),
            query.Search?.Trim().ToLowerInvariant());

        if (query.Page > 1 && cache.TryGetValue(key, out List<RankedUser>? cached) && cached is not null)
        {
            return cached;
        }

        var ranking = await RankAsync(query, viewer, cancellationToken);

        cache.Set(key, ranking, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = RankingLifetime, Size = Math.Max(1, ranking.Count) });

        return ranking;
    }

    private async Task<List<RankedUser>> RankAsync(DiscoverUsersQuery query, ViewerProfile viewer, CancellationToken cancellationToken)
    {
        var hasEnrollment = viewer.HasEnrollment;
        var viewerUniversityId = viewer.UniversityId;
        var viewerFieldOfStudyId = viewer.FieldOfStudyId;
        var viewerDegreeLevel = viewer.DegreeLevel;
        var viewerStartYear = viewer.StartYear;
        var viewerLocation = viewer.Location;
        var viewerInterests = viewer.Interests;
        var viewerTeachIds = viewer.TeachSkillIds;
        var viewerLearnIds = viewer.LearnSkillIds;

        var enrollments = DiscoverableStudents.For(dbContext, viewer.Id, viewerUniversityId)
            .Matching(query.FieldOfStudyId, query.DegreeLevel, query.Interest, query.Search);

        if (query.Scope == DiscoveryScope.Nearby)
        {
            enrollments = enrollments.Where(x => x.UniversityId == viewerUniversityId
                || x.University!.Location.Distance(viewerLocation) <= DiscoverableStudents.NearbyMeters);
        }

        if (query.UniversityId is not null)
        {
            enrollments = enrollments.Where(x => x.UniversityId == query.UniversityId);
        }

        return await enrollments
            .Select(x => new
            {
                x.UserId,
                x.User!.CreatedAt,
                SameUniversity = x.UniversityId == viewerUniversityId,
                SameFieldOfStudy = hasEnrollment && x.FieldOfStudyId == viewerFieldOfStudyId,
                SameDegreeLevel = hasEnrollment && x.DegreeLevel == viewerDegreeLevel,
                SameStartYear = hasEnrollment && x.StartYear == viewerStartYear,
                SimilarStartYear = hasEnrollment
                    && (x.StartYear == viewerStartYear + 1 || x.StartYear == viewerStartYear - 1),
                DistanceMeters = viewerLocation == null
                    ? (double?)null
                    : x.University!.Location.Distance(viewerLocation),
                SharedInterestCount = x.User.Interests.Count(i => viewerInterests.Contains(i.ToLower())),
                TheyTeachCount = x.User.Skills.Count(s => s.Kind == SkillKindEnum.Teach && viewerLearnIds.Contains(s.SkillId)),
                YouTeachCount = x.User.Skills.Count(s => s.Kind == SkillKindEnum.Learn && viewerTeachIds.Contains(s.SkillId))
            })
            .Select(x => new
            {
                x.UserId,
                x.CreatedAt,
                Score = (x.SameFieldOfStudy ? FieldOfStudyPoints : 0)
                    + (x.SameDegreeLevel ? DegreeLevelPoints : 0)
                    + (x.SameStartYear ? SameStartYearPoints : x.SimilarStartYear ? SimilarStartYearPoints : 0)
                    + (x.SameUniversity ? SameUniversityPoints : 0)
                    + (!x.SameUniversity && x.DistanceMeters <= DiscoverableStudents.NearbyMeters ? NearbyUniversityPoints : 0)
                    + Math.Min(x.SharedInterestCount * InterestPoints, MaxInterestPoints)
                    + Math.Min(x.TheyTeachCount * TheyTeachPoints, MaxTheyTeachPoints)
                    + Math.Min(x.YouTeachCount * YouTeachPoints, MaxYouTeachPoints)
                    + (x.TheyTeachCount > 0 && x.YouTeachCount > 0 ? SkillSwapPoints : 0)
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.CreatedAt)
            .ThenBy(x => x.UserId)
            .Take(MaxRankedUsers)
            .Select(x => new RankedUser(x.UserId, x.Score))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<UserSummaryResponse>> GetPageItemsAsync(List<RankedUser> page, ViewerProfile viewer, CancellationToken cancellationToken)
    {
        var pageUserIds = page.Select(x => x.UserId).ToList();
        var viewerLocation = viewer.Location;

        // Checked again here, so someone who blocked the viewer or hid their profile since the ranking drops out.
        var rows = await DiscoverableStudents.For(dbContext, viewer.Id, viewer.UniversityId)
            .Where(x => pageUserIds.Contains(x.UserId))
            .Select(x => new
            {
                x.UserId,
                x.User!.DisplayName,
                x.User.AvatarUrl,
                x.User.Interests,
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
                DistanceMeters = viewerLocation == null
                    ? (double?)null
                    : x.University.Location.Distance(viewerLocation)
            })
            .ToDictionaryAsync(x => x.UserId, cancellationToken);

        var viewerTeachIds = viewer.TeachSkillIds;
        var viewerLearnIds = viewer.LearnSkillIds;

        var skillMatches = viewerTeachIds.Count == 0 && viewerLearnIds.Count == 0
            ? []
            : await dbContext.UserSkills
                .Where(x => pageUserIds.Contains(x.UserId)
                    && ((x.Kind == SkillKindEnum.Teach && viewerLearnIds.Contains(x.SkillId))
                        || (x.Kind == SkillKindEnum.Learn && viewerTeachIds.Contains(x.SkillId))))
                .OrderBy(x => x.Skill!.Name)
                .Select(x => new { x.UserId, x.Kind, x.Skill!.Name })
                .ToListAsync(cancellationToken);

        var skillMatchesByUser = skillMatches.ToLookup(x => x.UserId);

        return page
            .Where(x => rows.ContainsKey(x.UserId))
            .Select(ranked =>
            {
                var row = rows[ranked.UserId];
                var reasons = new List<MatchReason>();

                var theyTeach = skillMatchesByUser[row.UserId].Where(m => m.Kind == SkillKindEnum.Teach).Select(m => m.Name).ToList();
                var youTeach = skillMatchesByUser[row.UserId].Where(m => m.Kind == SkillKindEnum.Learn).Select(m => m.Name).ToList();

                if (theyTeach.Count > 0 && youTeach.Count > 0)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SkillSwap, Value = theyTeach[0] });
                }
                else if (theyTeach.Count > 0)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.CanTeachYou, Value = theyTeach[0] });
                }
                else if (youTeach.Count > 0)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.WantsToLearnFromYou, Value = youTeach[0] });
                }

                if (viewer.HasEnrollment && row.FieldOfStudy.Id == viewer.FieldOfStudyId)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SameFieldOfStudy, Value = row.FieldOfStudy.Name });
                }

                if (viewer.HasEnrollment && row.DegreeLevel == viewer.DegreeLevel)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SameDegreeLevel, Value = row.DegreeLevel.ToString() });
                }

                if (viewer.HasEnrollment && row.StartYear == viewer.StartYear)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SameStartYear, Value = row.StartYear.ToString() });
                }
                else if (viewer.HasEnrollment && Math.Abs(row.StartYear - viewer.StartYear) == 1)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SimilarStartYear, Value = row.StartYear.ToString() });
                }

                if (row.University.Id == viewer.UniversityId)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SameUniversity, Value = row.University.Name });
                }
                else if (row.DistanceMeters <= DiscoverableStudents.NearbyMeters)
                {
                    var kilometers = Math.Max(1, (int)Math.Round(row.DistanceMeters!.Value / 1000));

                    reasons.Add(new MatchReason { Code = MatchReasonCode.NearbyUniversity, Value = kilometers.ToString() });
                }

                var sharedInterests = row.Interests
                    .Where(i => viewer.Interests.Contains(i.ToLowerInvariant()))
                    .ToList();

                if (sharedInterests.Count > 0)
                {
                    reasons.Add(new MatchReason { Code = MatchReasonCode.SharedInterests, Value = sharedInterests.Count.ToString() });
                }

                return new UserSummaryResponse
                {
                    Id = row.UserId,
                    DisplayName = row.DisplayName,
                    AvatarUrl = row.AvatarUrl,
                    University = row.University,
                    FieldOfStudy = row.FieldOfStudy,
                    DegreeLevel = row.DegreeLevel,
                    SharedInterests = sharedInterests,
                    MatchScore = ranked.Score,
                    MatchReasons = reasons
                };
            })
            .ToList();
    }

    private static PagedResponse<UserSummaryResponse> Empty(DiscoverUsersQuery query) => new()
    {
        Items = [],
        Page = query.Page,
        PageSize = query.PageSize,
        HasMore = false
    };
}
