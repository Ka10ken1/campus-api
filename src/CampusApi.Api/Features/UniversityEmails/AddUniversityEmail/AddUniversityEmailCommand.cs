using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.UniversityEmails.Dtos;

namespace CampusApi.Api.Features.UniversityEmails.AddUniversityEmail;

public record AddUniversityEmailCommand(Guid UserId, string Email) : ICommand<UniversityEmailResponse>;
