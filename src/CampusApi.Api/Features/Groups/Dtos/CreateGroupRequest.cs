namespace CampusApi.Api.Features.Groups.Dtos;

public record CreateGroupRequest(string? Name, string? Description, List<Guid>? MemberIds);
