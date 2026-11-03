namespace CampusApi.Api.Features.UniversityEmails.Dtos;

public record VerifyUniversityEmailRequest(Guid UniversityEmailId, string Code);
