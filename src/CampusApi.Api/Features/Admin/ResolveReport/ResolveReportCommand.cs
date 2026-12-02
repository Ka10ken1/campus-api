using CampusApi.Api.Common.Cqrs;
using CampusApi.Data.Enums.Moderation;
using MediatR;

namespace CampusApi.Api.Features.Admin.ResolveReport;

public record ResolveReportCommand(Guid ReportId, UserReportStatusEnum Resolution, string? Note) : ICommand<Unit>;
