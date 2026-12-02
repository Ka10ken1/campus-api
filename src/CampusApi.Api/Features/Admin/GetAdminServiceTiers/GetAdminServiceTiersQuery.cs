using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Admin.Dtos;

namespace CampusApi.Api.Features.Admin.GetAdminServiceTiers;

public record GetAdminServiceTiersQuery : IQuery<List<AdminServiceTierResponse>>;
