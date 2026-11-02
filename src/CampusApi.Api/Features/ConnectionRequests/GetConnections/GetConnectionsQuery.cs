using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.ConnectionRequests.Dtos;

namespace CampusApi.Api.Features.ConnectionRequests.GetConnections;

public record GetConnectionsQuery : IQuery<List<ConnectionResponse>>;
