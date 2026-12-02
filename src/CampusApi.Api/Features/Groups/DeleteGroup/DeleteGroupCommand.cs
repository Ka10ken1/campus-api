using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Groups.DeleteGroup;

public record DeleteGroupCommand(Guid GroupId) : ICommand<Unit>;
