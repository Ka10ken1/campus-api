using CampusApi.Data.Enums.Moderation;

namespace CampusApi.Api.Features.Admin.Dtos;

public record ResolveReportRequest(UserReportStatusEnum Resolution, string? Note);
