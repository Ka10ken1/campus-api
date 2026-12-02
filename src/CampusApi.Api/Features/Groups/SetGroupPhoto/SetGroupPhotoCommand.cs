using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Groups.SetGroupPhoto;

public record SetGroupPhotoCommand(Guid GroupId, Guid FileId) : ICommand<Unit>;
