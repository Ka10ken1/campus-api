using CampusApi.Data.Enums.Messaging;


namespace CampusApi.Api.Features.Groups.Dtos;

public record GroupMemberResponse
{
    public required Guid UserId { get; init; }
    public required string DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public required bool IsDeactivated { get; init; }
    public required ParticipantRoleEnum Role { get; init; }
    public required DateTimeOffset JoinedAt { get; init; }
}
