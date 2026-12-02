using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Universities.Dtos;

namespace CampusApi.Api.Features.Universities.GetUniversities;

public record GetUniversitiesQuery : IQuery<List<UniversityDetailsResponse>>;
