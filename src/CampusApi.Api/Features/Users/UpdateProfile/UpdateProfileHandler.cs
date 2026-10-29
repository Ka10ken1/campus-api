using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.UpdateProfile;

public class UpdateProfileHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : ICommandHandler<UpdateProfileCommand, Unit>
{
    private const int DisplayNameMaxLength = 100;
    private const int BioMaxLength = 500;
    private const int AvatarUrlMaxLength = 2048;
    private const int MaxInterests = 10;
    private const int InterestMaxLength = 40;

    public async Task<Unit> Handle(UpdateProfileCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var displayName = NormalizeDisplayName(command.DisplayName);
        var bio = NormalizeBio(command.Bio);
        var avatarUrl = NormalizeAvatarUrl(command.AvatarUrl);
        var interests = NormalizeInterests(command.Interests);

        var user = await dbContext.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), userId);

        user.DisplayName = displayName;
        user.Bio = bio;
        user.AvatarUrl = avatarUrl;
        user.Interests = interests;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }

    private static string NormalizeDisplayName(string? value)
    {
        var displayName = value?.Trim();

        if (string.IsNullOrEmpty(displayName))
        {
            throw new BadRequestException("Display name is required.");
        }

        if (displayName.Length > DisplayNameMaxLength)
        {
            throw new BadRequestException($"Display name can be at most {DisplayNameMaxLength} characters.");
        }

        return displayName;
    }

    private static string? NormalizeBio(string? value)
    {
        var bio = value?.Trim();

        if (string.IsNullOrEmpty(bio))
        {
            return null;
        }

        if (bio.Length > BioMaxLength)
        {
            throw new BadRequestException($"Bio can be at most {BioMaxLength} characters.");
        }

        return bio;
    }

    private static string? NormalizeAvatarUrl(string? value)
    {
        var avatarUrl = value?.Trim();

        if (string.IsNullOrEmpty(avatarUrl))
        {
            return null;
        }

        if (avatarUrl.Length > AvatarUrlMaxLength
            || !Uri.TryCreate(avatarUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new BadRequestException("Avatar URL must be a valid https URL.");
        }

        return avatarUrl;
    }

    private static List<string> NormalizeInterests(List<string>? values)
    {
        var interests = (values ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (interests.Count > MaxInterests)
        {
            throw new BadRequestException($"You can add at most {MaxInterests} interests.");
        }

        if (interests.Any(x => x.Length > InterestMaxLength))
        {
            throw new BadRequestException($"Each interest can be at most {InterestMaxLength} characters.");
        }

        return interests;
    }
}
