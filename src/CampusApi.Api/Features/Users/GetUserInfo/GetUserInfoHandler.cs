using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Enrollments.Dtos;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Policies;
using CampusApi.Api.Features.Policies.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Users;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.GetUserInfo;

public class GetUserInfoHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : IQueryHandler<GetUserInfoQuery, UserInfoResponse>
{
    public async Task<UserInfoResponse> Handle(GetUserInfoQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var userInfo = await dbContext.Users
            .Where(x => x.Id == userId)
            .Select(x => new UserInfoResponse
            {
                Id = x.Id,
                DisplayName = x.DisplayName,
                Email = x.Email,
                EmailVerified = x.EmailVerified,
                AvatarUrl = x.AvatarUrl,
                Bio = x.Bio,
                Interests = x.Interests,
                CanTeach = x.Skills.Where(s => s.Kind == SkillKindEnum.Teach).Select(s => s.Skill!.Name).OrderBy(n => n).ToList(),
                WantsToLearn = x.Skills.Where(s => s.Kind == SkillKindEnum.Learn).Select(s => s.Skill!.Name).OrderBy(n => n).ToList(),
                Privacy = new PrivacySettingsResponse
                {
                    ProfileVisibility = x.ProfileVisibility,
                    MessagePermission = x.MessagePermission
                },
                IsStudent = x.UniversityEmails.Any(e => e.VerifiedAt != null)
            })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(userInfo, nameof(User), userId);

        var currentEnrollment = await dbContext.Enrollments
            .Where(x => x.UserId == userId && x.EndedAt == null)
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

        var now = timeProvider.GetUtcNow();

        var pendingPolicies = await dbContext.Policies
            .Where(x => x.PublishedAt <= now
                && !dbContext.Policies.Any(o => o.Type == x.Type && o.Version > x.Version && o.PublishedAt <= now)
                && !dbContext.AcceptedPolicies.Any(a => a.UserId == userId && a.PolicyId == x.Id))
            .OrderBy(x => x.Type)
            .Select(x => new { x.Id, x.Type, x.Version, x.PublishedAt })
            .ToListAsync(cancellationToken);

        return userInfo with
        {
            CurrentEnrollment = currentEnrollment,
            PendingPolicies = pendingPolicies
                .Select(x => new PolicyResponse
                {
                    Id = x.Id,
                    Type = x.Type,
                    Title = PolicySlugs.TitleFor(x.Type),
                    Slug = PolicySlugs.For(x.Type),
                    Version = x.Version,
                    PublishedAt = x.PublishedAt
                })
                .ToList()
        };
    }
}
