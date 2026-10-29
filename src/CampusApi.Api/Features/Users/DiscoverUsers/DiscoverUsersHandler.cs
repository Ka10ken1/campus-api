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

namespace CampusApi.Api.Features.Users.DiscoverUsers;

public class DiscoverUsersHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<DiscoverUsersQuery, PagedResponse<UserSummaryResponse>>
{
    private const int MaxPageSize = 50;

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
                    .Select(e => new { e.UniversityId, e.FieldOfStudyId })
                    .FirstOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(viewer, nameof(User), viewerId);

        var viewerUniversityId = viewer.Enrollment?.UniversityId;
        var viewerFieldOfStudyId = viewer.Enrollment?.FieldOfStudyId;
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
                SameUniversity = x.UniversityId == viewerUniversityId,
                SameFieldOfStudy = x.FieldOfStudyId == viewerFieldOfStudyId,
                SharedInterestCount = x.User.Interests.Count(i => viewerInterests.Contains(i.ToLower()))
            })
            .OrderByDescending(x => x.SameUniversity && x.SameFieldOfStudy)
            .ThenByDescending(x => x.SameUniversity)
            .ThenByDescending(x => x.SameFieldOfStudy)
            .ThenByDescending(x => x.SharedInterestCount)
            .ThenByDescending(x => x.CreatedAt)
            .ThenBy(x => x.UserId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize + 1)
            .ToListAsync(cancellationToken);

        var items = rows
            .Take(query.PageSize)
            .Select(x => new UserSummaryResponse
            {
                Id = x.UserId,
                DisplayName = x.DisplayName,
                AvatarUrl = x.AvatarUrl,
                University = x.University,
                FieldOfStudy = x.FieldOfStudy,
                DegreeLevel = x.DegreeLevel,
                SharedInterests = x.Interests
                    .Where(i => viewerInterests.Contains(i.ToLowerInvariant()))
                    .ToList()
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
