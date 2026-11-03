using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.UniversityEmails.Dtos;

namespace CampusApi.Api.Features.UniversityEmails.VerifyUniversityEmail;

public record VerifyUniversityEmailCommand(Guid UniversityEmailId, string Code) : ICommand<UniversityEmailResponse>;
