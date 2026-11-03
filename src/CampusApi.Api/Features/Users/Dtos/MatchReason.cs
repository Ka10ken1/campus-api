namespace CampusApi.Api.Features.Users.Dtos;

public record MatchReason
{
    public required MatchReasonCode Code { get; init; }
    public string? Value { get; init; }
}
