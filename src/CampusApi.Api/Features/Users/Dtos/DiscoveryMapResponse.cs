namespace CampusApi.Api.Features.Users.Dtos;

public record DiscoveryMapResponse
{
    public Guid? HomeUniversityId { get; init; }
    public required double NearbyRadiusMeters { get; init; }
    public required bool AllUniversities { get; init; }
    public required List<DiscoveryMapUniversityResponse> Universities { get; init; }
}

public record DiscoveryMapUniversityResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public double? DistanceMeters { get; init; }
    public required int StudentCount { get; init; }
    public required bool IsInScope { get; init; }
}
