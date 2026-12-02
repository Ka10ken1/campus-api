using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanEntry;

public record DeleteStudyPlanEntryCommand(Guid PlanId, Guid EntryId) : ICommand<Unit>;
