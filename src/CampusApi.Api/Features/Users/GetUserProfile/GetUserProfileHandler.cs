using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.Enrollments.Dtos;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Connections;
using CampusApi.Data.Enums.Users;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Conversations.Shared;

namespace CampusApi.Api.Features.Users.GetUserProfile;

public class GetUserProfileHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IMessagingPolicy messagingPolicy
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
                CanTeach = x.Skills.Where(s => s.Kind == SkillKindEnum.Teach).Select(s => s.Skill!.Name).OrderBy(n => n).ToList(),
                WantsToLearn = x.Skills.Where(s => s.Kind == SkillKindEnum.Learn).Select(s => s.Skill!.Name).OrderBy(n => n).ToList(),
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

        var blockedByThem = await dbContext.BlockedUsers
            .AnyAsync(x => x.UserId == user.Id && x.BlockedUserId == viewerId, cancellationToken);

        if (blockedByThem)
        {
            EntityNotFoundException.Throw(nameof(User), query.UserId);
        }

        var isBlocked = await dbContext.BlockedUsers
            .AnyAsync(x => x.UserId == viewerId && x.BlockedUserId == user.Id, cancellationToken);

        var connection = await dbContext.ConnectionRequests
            .Where(x => (x.Status == ConnectionRequestStatusEnum.Pending || x.Status == ConnectionRequestStatusEnum.Accepted)
                        && ((x.RequesterUserId == viewerId && x.ReceiverUserId == user.Id)
                            || (x.RequesterUserId == user.Id && x.ReceiverUserId == viewerId)))
            .Select(x => new ProfileConnectionResponse
            {
                RequestId = x.Id,
                Status = x.Status,
                Direction = x.RequesterUserId == viewerId ? ConnectionRequestDirection.Outgoing : ConnectionRequestDirection.Incoming
            })
            .FirstOrDefaultAsync(cancellationToken);

        return new UserProfileResponse
        {
            Id = user.Id,
            DisplayName = user.DisplayName,
            AvatarUrl = user.AvatarUrl,
            Bio = user.Bio,
            Interests = user.Interests,
            CanTeach = user.CanTeach,
            WantsToLearn = user.WantsToLearn,
            IsStudent = user.IsStudent,
            CurrentEnrollment = currentEnrollment,
            IsBlocked = isBlocked,
            CanMessage = !isSelf && await messagingPolicy.CanMessageAsync(viewerId, user.Id, cancellationToken),
            Connection = connection
        };
    }

    private static bool CanView(ProfileVisibilityEnum visibility, bool sameUniversity) => visibility switch
    {
        ProfileVisibilityEnum.Everyone => true,
        ProfileVisibilityEnum.SameUniversity => sameUniversity,
        _ => false
    };
}
