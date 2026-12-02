using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Groups.RemoveGroupPhoto;

public record RemoveGroupPhotoCommand(Guid GroupId) : ICommand<Unit>;
