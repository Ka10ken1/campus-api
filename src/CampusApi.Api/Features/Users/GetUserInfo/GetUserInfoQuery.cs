using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Users.Dtos;

namespace CampusApi.Api.Features.Users.GetUserInfo;

public record GetUserInfoQuery : IQuery<UserInfoResponse>;
