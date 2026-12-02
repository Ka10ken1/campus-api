using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.ConnectionRequests.Dtos;

namespace CampusApi.Api.Features.ConnectionRequests.GetConnections;

public record GetConnectionsQuery : IQuery<List<ConnectionResponse>>;
