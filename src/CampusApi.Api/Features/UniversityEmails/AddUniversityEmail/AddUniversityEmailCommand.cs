using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.UniversityEmails.Dtos;

namespace CampusApi.Api.Features.UniversityEmails.AddUniversityEmail;

public record AddUniversityEmailCommand(string Email) : ICommand<UniversityEmailResponse>;
