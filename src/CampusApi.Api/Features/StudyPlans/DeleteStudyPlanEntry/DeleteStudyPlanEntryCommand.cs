using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanEntry;

public record DeleteStudyPlanEntryCommand(Guid PlanId, Guid EntryId) : ICommand<Unit>;
