using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.BlockedUsers.Dtos;

namespace CampusApi.Api.Features.BlockedUsers.GetBlockedUsers;

public record GetBlockedUsersQuery : IQuery<List<BlockedUserResponse>>;
