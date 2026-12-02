using CampusApi.Data.Enums.Messaging;


namespace CampusApi.Api.Features.Groups.Dtos;

public record GroupResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public string? PhotoUrl { get; init; }
    public required ParticipantRoleEnum MyRole { get; init; }
    public required List<GroupMemberResponse> Members { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}
