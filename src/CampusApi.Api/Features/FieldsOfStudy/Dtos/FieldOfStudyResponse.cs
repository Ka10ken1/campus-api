namespace CampusApi.Api.Features.FieldsOfStudy.Dtos;

public record FieldOfStudyResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
}
