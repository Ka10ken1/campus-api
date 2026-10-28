namespace CampusApi.Api.Features.Universities.Dtos;

public record UniversityResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
}
