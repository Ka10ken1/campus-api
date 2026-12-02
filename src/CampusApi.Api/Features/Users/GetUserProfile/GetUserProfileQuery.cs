using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Users.Dtos;

namespace CampusApi.Api.Features.Users.GetUserProfile;

public record GetUserProfileQuery(Guid UserId) : IQuery<UserProfileResponse>;
