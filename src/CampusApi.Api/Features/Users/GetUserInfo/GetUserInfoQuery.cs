using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Users.Dtos;

namespace CampusApi.Api.Features.Users.GetUserInfo;

public record GetUserInfoQuery(Guid UserId) : IQuery<UserInfoResponse>;
