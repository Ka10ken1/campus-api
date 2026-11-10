using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Admin.Dtos;

public record ResolveReportRequest(UserReportStatus Resolution, string? Note);
