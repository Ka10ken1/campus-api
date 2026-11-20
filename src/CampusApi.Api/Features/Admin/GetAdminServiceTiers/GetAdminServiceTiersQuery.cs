using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Admin.Dtos;

namespace CampusApi.Api.Features.Admin.GetAdminServiceTiers;

public record GetAdminServiceTiersQuery : IQuery<List<AdminServiceTierResponse>>;
