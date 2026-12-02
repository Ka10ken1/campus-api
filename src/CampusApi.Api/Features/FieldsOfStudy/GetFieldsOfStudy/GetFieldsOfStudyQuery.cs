using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;

namespace CampusApi.Api.Features.FieldsOfStudy.GetFieldsOfStudy;

public record GetFieldsOfStudyQuery : IQuery<List<FieldOfStudyResponse>>;
