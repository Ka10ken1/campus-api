using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Users.SetAvatar;

public record SetAvatarCommand(Guid FileId) : ICommand<Unit>;
