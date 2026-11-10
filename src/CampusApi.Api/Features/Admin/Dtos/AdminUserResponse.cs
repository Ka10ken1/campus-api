namespace CampusApi.Api.Features.Admin.Dtos;

public record AdminUserResponse
{
    public required Guid Id { get; init; }
    public required string DisplayName { get; init; }
}
