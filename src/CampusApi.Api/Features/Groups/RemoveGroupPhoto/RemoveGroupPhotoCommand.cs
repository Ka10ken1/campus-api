using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Groups.RemoveGroupPhoto;

public record RemoveGroupPhotoCommand(Guid GroupId) : ICommand<Unit>;
