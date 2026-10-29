namespace CampusApi.Api.Features.Universities.Dtos;

public record UniversityDetailsResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Country { get; init; }
    public required string City { get; init; }
}
