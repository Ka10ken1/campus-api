using CampusApi.Data;
using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users;

/// Who a viewer may find in Discover. The list and the map both start here, so neither can show someone the other hides.
public static class DiscoverableStudents
{
    /// How close another university must be to count as nearby, and so be included on the free tier.
    public const double NearbyMeters = 5000;

    public static IQueryable<Enrollment> For(CampusDbContext dbContext, Guid viewerId, Guid? viewerUniversityId) =>
        dbContext.Enrollments
            .Where(x => x.EndedAt == null
                && x.UserId != viewerId
                && !x.User!.IsDeactivated
                && !dbContext.BlockedUsers.Any(b => (b.UserId == viewerId && b.BlockedUserId == x.UserId)
                    || (b.UserId == x.UserId && b.BlockedUserId == viewerId))
                && (x.User.ProfileVisibility == ProfileVisibility.Everyone
                    || (x.User.ProfileVisibility == ProfileVisibility.SameUniversity && x.UniversityId == viewerUniversityId)));

    public static IQueryable<Enrollment> Matching(
        this IQueryable<Enrollment> enrollments,
        Guid? fieldOfStudyId,
        DegreeLevel? degreeLevel,
        string? interest,
        string? search)
    {
        if (fieldOfStudyId is not null)
        {
            enrollments = enrollments.Where(x => x.FieldOfStudyId == fieldOfStudyId);
        }

        if (degreeLevel is not null)
        {
            enrollments = enrollments.Where(x => x.DegreeLevel == degreeLevel);
        }

        if (!string.IsNullOrWhiteSpace(interest))
        {
            var normalizedInterest = interest.Trim().ToLowerInvariant();

            enrollments = enrollments.Where(x => x.User!.Interests.Any(i => i.ToLower() == normalizedInterest));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{EscapeLikePattern(search.Trim())}%";

            enrollments = enrollments.Where(x => EF.Functions.ILike(x.User!.DisplayName, pattern, @"\"));
        }

        return enrollments;
    }

    private static string EscapeLikePattern(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
