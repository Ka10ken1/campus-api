using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Groups.UpdateGroup;

public record UpdateGroupCommand(Guid GroupId, string? Name, string? Description) : ICommand<Unit>;
