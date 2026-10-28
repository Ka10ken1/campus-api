using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.UniversityEmails.Dtos;

namespace CampusApi.Api.Features.UniversityEmails.GetUniversityEmails;

public record GetUniversityEmailsQuery : IQuery<List<UniversityEmailResponse>>;
