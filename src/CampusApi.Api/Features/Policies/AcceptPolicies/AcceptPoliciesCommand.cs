using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Policies.AcceptPolicies;

public record AcceptPoliciesCommand(List<Guid>? PolicyIds) : ICommand<Unit>;
