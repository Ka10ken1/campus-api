using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.ConnectionRequests.Dtos;

public record ProfileConnectionResponse
{
    public required Guid RequestId { get; init; }
    public required ConnectionRequestStatus Status { get; init; }
    public required ConnectionRequestDirection Direction { get; init; }
}
