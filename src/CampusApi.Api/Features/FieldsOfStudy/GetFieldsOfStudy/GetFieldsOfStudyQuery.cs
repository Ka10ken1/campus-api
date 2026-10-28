using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;

namespace CampusApi.Api.Features.FieldsOfStudy.GetFieldsOfStudy;

public record GetFieldsOfStudyQuery : IQuery<List<FieldOfStudyResponse>>;
