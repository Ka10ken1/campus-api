using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Policies.AcceptPolicies;

public record AcceptPoliciesCommand(List<Guid>? PolicyIds) : ICommand<Unit>;
