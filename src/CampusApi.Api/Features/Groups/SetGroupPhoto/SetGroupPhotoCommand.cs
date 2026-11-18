using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Groups.SetGroupPhoto;

public record SetGroupPhotoCommand(Guid GroupId, Guid FileId) : ICommand<Unit>;
