using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Users.RemoveAvatar;

public record RemoveAvatarCommand : ICommand<Unit>;
