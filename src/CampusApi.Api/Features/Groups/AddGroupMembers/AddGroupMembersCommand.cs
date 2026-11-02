using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Groups.AddGroupMembers;

public record AddGroupMembersCommand(Guid GroupId, List<Guid>? UserIds) : ICommand<Unit>;
