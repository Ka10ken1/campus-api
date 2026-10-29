using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Users.UpdateProfile;

public record UpdateProfileCommand(
    string DisplayName,
    string? Bio,
    string? AvatarUrl,
    List<string>? Interests) : ICommand<Unit>;
