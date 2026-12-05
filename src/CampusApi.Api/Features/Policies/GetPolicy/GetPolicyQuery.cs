using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Policies.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Policies.GetPolicy;

public record GetPolicyQuery(PolicyType Type) : IQuery<PolicyContentResponse>;
