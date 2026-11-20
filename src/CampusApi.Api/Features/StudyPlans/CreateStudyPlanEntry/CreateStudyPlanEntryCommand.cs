using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanEntry;

public record CreateStudyPlanEntryCommand(
    Guid PlanId,
    DateOnly StudiedOn,
    int Minutes,
    List<Guid>? TopicIds) : ICommand<StudyPlanEntryResponse>;
