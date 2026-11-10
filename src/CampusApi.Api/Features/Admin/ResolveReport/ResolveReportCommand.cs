using CampusApi.Api.Common.Messaging;
using CampusApi.Data.Enums;
using MediatR;

namespace CampusApi.Api.Features.Admin.ResolveReport;

public record ResolveReportCommand(Guid ReportId, UserReportStatus Resolution, string? Note) : ICommand<Unit>;
