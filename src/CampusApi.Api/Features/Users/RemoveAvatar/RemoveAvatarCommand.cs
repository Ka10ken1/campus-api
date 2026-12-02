using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Users.RemoveAvatar;

public record RemoveAvatarCommand : ICommand<Unit>;
