using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Groups.RemoveGroupMember;

public record RemoveGroupMemberCommand(Guid GroupId, Guid UserId) : ICommand<Unit>;
