using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Policies.Dtos;

namespace CampusApi.Api.Features.Policies.GetPolicies;

public record GetPoliciesQuery : IQuery<List<PolicyResponse>>;
