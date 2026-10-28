using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.GetUserInfo;

public class GetUserInfoHandler(
    CampusDbContext dbContext,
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
                IsStudent = x.UniversityEmails.Any(e => e.VerifiedAt != null)
            })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(userInfo, nameof(User), userId);

        return userInfo;
    }
}
