using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Groups.Dtos;

namespace CampusApi.Api.Features.Groups.GetGroup;

public record GetGroupQuery(Guid GroupId) : IQuery<GroupResponse>;
