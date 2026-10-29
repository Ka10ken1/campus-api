using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Enrollments.Dtos;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.GetUserProfile;

public class GetUserProfileHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetUserProfileQuery, UserProfileResponse>
{
    public async Task<UserProfileResponse> Handle(GetUserProfileQuery query, CancellationToken cancellationToken)
    {
        var viewerId = currentUser.UserId;

        var user = await dbContext.Users
            .Where(x => x.Id == query.UserId)
            .Select(x => new
            {
                x.Id,
                x.DisplayName,
                x.AvatarUrl,
                x.Bio,
                x.Interests,
                x.ProfileVisibility,
                x.MessagePermission,
                IsStudent = x.UniversityEmails.Any(e => e.VerifiedAt != null)
            })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), query.UserId);

        var currentEnrollment = await dbContext.Enrollments
            .Where(x => x.UserId == user.Id && x.EndedAt == null)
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
            .FirstOrDefaultAsync(cancellationToken);

        var viewerUniversityId = await dbContext.Enrollments
            .Where(x => x.UserId == viewerId && x.EndedAt == null)
            .Select(x => (Guid?)x.UniversityId)
            .FirstOrDefaultAsync(cancellationToken);

        var isSelf = user.Id == viewerId;
        var sameUniversity = viewerUniversityId is not null && viewerUniversityId == currentEnrollment?.University.Id;

        // A profile the viewer may not see answers like a missing one, so its existence isn't revealed.
        if (!isSelf && !CanView(user.ProfileVisibility, sameUniversity))
        {
            EntityNotFoundException.Throw(nameof(User), query.UserId);
        }

        return new UserProfileResponse
        {
            Id = user.Id,
            DisplayName = user.DisplayName,
            AvatarUrl = user.AvatarUrl,
            Bio = user.Bio,
            Interests = user.Interests,
            IsStudent = user.IsStudent,
            CurrentEnrollment = currentEnrollment,
            CanMessage = !isSelf && CanMessage(user.MessagePermission, sameUniversity)
        };
    }

    private static bool CanView(ProfileVisibility visibility, bool sameUniversity) => visibility switch
    {
        ProfileVisibility.Everyone => true,
        ProfileVisibility.SameUniversity => sameUniversity,
        _ => false
    };

    private static bool CanMessage(MessagePermission permission, bool sameUniversity) => permission switch
    {
        MessagePermission.Everyone => true,
        MessagePermission.SameUniversity => sameUniversity,
        _ => false
    };
}
