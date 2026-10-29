using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Universities.Dtos;

namespace CampusApi.Api.Features.Universities.GetUniversities;

public record GetUniversitiesQuery : IQuery<List<UniversityDetailsResponse>>;
