using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Groups.Dtos;

namespace CampusApi.Api.Features.Groups.GetGroup;

public record GetGroupQuery(Guid GroupId) : IQuery<GroupResponse>;
