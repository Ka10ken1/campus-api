namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record CreateStudyPlanEntryRequest(
    DateOnly StudiedOn,
    int Minutes,
    List<Guid>? TopicIds);
