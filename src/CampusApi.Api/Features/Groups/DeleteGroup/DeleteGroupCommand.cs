using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Groups.DeleteGroup;

public record DeleteGroupCommand(Guid GroupId) : ICommand<Unit>;
