namespace CampusApi.Api.Features.Groups.Dtos;

public record AddGroupMembersRequest(List<Guid>? UserIds);
