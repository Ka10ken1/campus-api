using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Data.Enums.Connections;

namespace CampusApi.Api.Features.ConnectionRequests.GetConnectionRequests;

public record GetConnectionRequestsQuery(
    ConnectionRequestDirection Direction,
    ConnectionRequestStatusEnum Status
) : IQuery<List<ConnectionRequestResponse>>;
