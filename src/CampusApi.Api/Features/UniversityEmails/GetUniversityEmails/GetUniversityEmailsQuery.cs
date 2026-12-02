using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.UniversityEmails.Dtos;

namespace CampusApi.Api.Features.UniversityEmails.GetUniversityEmails;

public record GetUniversityEmailsQuery : IQuery<List<UniversityEmailResponse>>;
