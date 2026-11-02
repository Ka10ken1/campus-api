using CampusApi.Api.Common.Messaging;

namespace CampusApi.Api.Features.Groups.CreateGroup;

public record CreateGroupCommand(string? Name, string? Description, List<Guid>? MemberIds) : ICommand<Guid>;
