using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.ConnectionRequests.GetConnectionRequests;

public record GetConnectionRequestsQuery(
    ConnectionRequestDirection Direction,
    ConnectionRequestStatus Status
) : IQuery<List<ConnectionRequestResponse>>;
