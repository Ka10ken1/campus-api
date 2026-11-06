using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Users.UpdateProfile;

public record UpdateProfileCommand(
    string DisplayName,
    string? Bio,
    List<string>? Interests,
    List<string>? CanTeach,
    List<string>? WantsToLearn) : ICommand<Unit>;
