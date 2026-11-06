using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Users.SetAvatar;

public record SetAvatarCommand(Guid FileId) : ICommand<Unit>;
