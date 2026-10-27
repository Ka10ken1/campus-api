using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.GetUserInfo;

public class GetUserInfoHandler(
    CampusDbContext dbContext
) : IQueryHandler<GetUserInfoQuery, UserInfoResponse>
{
    public async Task<UserInfoResponse> Handle(GetUserInfoQuery query, CancellationToken cancellationToken)
    {
        var userInfo = await dbContext.Users
            .Where(x => x.Id == query.UserId)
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

        EntityNotFoundException.ThrowIfNull(userInfo, nameof(User), query.UserId);

        return userInfo;
    }
}
