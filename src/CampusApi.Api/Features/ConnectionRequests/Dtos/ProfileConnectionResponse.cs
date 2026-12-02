using CampusApi.Data.Enums.Connections;


namespace CampusApi.Api.Features.ConnectionRequests.Dtos;

public record ProfileConnectionResponse
{
    public required Guid RequestId { get; init; }
    public required ConnectionRequestStatusEnum Status { get; init; }
    public required ConnectionRequestDirection Direction { get; init; }
}
