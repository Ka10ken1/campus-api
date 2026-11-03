using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.RegularExpressions;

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
    private const int MaxSkills = 10;
    private const int SkillMaxLength = 40;
    private const int MaxSaveAttempts = 2;

    private record SkillInput(string Name, string NormalizedName);

    public async Task<Unit> Handle(UpdateProfileCommand command, CancellationToken cancellationToken)
    {
        var displayName = NormalizeDisplayName(command.DisplayName);
        var bio = NormalizeBio(command.Bio);
        var avatarUrl = NormalizeAvatarUrl(command.AvatarUrl);
        var interests = NormalizeInterests(command.Interests);
        var canTeach = command.CanTeach is null ? null : NormalizeSkills(command.CanTeach, "skills you can teach");
        var wantsToLearn = command.WantsToLearn is null ? null : NormalizeSkills(command.WantsToLearn, "skills you want to learn");

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await Save(displayName, bio, avatarUrl, interests, canTeach, wantsToLearn, cancellationToken);

                return Unit.Value;
            }
            catch (DbUpdateException e) when (attempt < MaxSaveAttempts
                && e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                dbContext.ChangeTracker.Clear();
            }
        }
    }

    private async Task Save(
        string displayName,
        string? bio,
        string? avatarUrl,
        List<string> interests,
        List<SkillInput>? canTeach,
        List<SkillInput>? wantsToLearn,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var user = await dbContext.Users
            .Include(x => x.Skills)
            .ThenInclude(x => x.Skill)
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), userId);

        var teachNames = canTeach?.Select(x => x.NormalizedName).ToHashSet() ?? CurrentSkillNames(user, SkillKind.Teach);
        var learnNames = wantsToLearn?.Select(x => x.NormalizedName).ToHashSet() ?? CurrentSkillNames(user, SkillKind.Learn);

        if (teachNames.Overlaps(learnNames))
        {
            throw new BadRequestException("A skill can't be in both the skills you can teach and the skills you want to learn.");
        }

        user.DisplayName = displayName;
        user.Bio = bio;
        user.AvatarUrl = avatarUrl;
        user.Interests = interests;

        if (canTeach is not null)
        {
            await SyncSkills(user, SkillKind.Teach, canTeach, cancellationToken);
        }

        if (wantsToLearn is not null)
        {
            await SyncSkills(user, SkillKind.Learn, wantsToLearn, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static HashSet<string> CurrentSkillNames(User user, SkillKind kind)
    {
        return user.Skills.Where(x => x.Kind == kind).Select(x => x.Skill!.NormalizedName).ToHashSet();
    }

    private async Task SyncSkills(User user, SkillKind kind, List<SkillInput> desired, CancellationToken cancellationToken)
    {
        var normalizedNames = desired.Select(x => x.NormalizedName).ToList();

        var skillsByName = await dbContext.Skills
            .Where(x => normalizedNames.Contains(x.NormalizedName))
            .ToDictionaryAsync(x => x.NormalizedName, cancellationToken);

        var desiredSkillIds = new HashSet<Guid>();

        foreach (var input in desired)
        {
            if (!skillsByName.TryGetValue(input.NormalizedName, out var skill))
            {
                skill = new Skill
                {
                    Id = Guid.NewGuid(),
                    Name = input.Name,
                    NormalizedName = input.NormalizedName
                };

                dbContext.Skills.Add(skill);
                skillsByName[input.NormalizedName] = skill;
            }

            desiredSkillIds.Add(skill.Id);
        }

        var current = user.Skills.Where(x => x.Kind == kind).ToList();

        foreach (var userSkill in current.Where(x => !desiredSkillIds.Contains(x.SkillId)))
        {
            dbContext.UserSkills.Remove(userSkill);
        }

        var currentSkillIds = current.Select(x => x.SkillId).ToHashSet();

        foreach (var skillId in desiredSkillIds.Where(x => !currentSkillIds.Contains(x)))
        {
            dbContext.UserSkills.Add(new UserSkill { UserId = user.Id, SkillId = skillId, Kind = kind });
        }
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

    private static List<SkillInput> NormalizeSkills(List<string> values, string label)
    {
        var skills = values
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => Regex.Replace(x, @"\s+", " ").Trim())
            .Where(x => x.Length > 0)
            .DistinctBy(x => x.ToLowerInvariant())
            .Select(x => new SkillInput(x, x.ToLowerInvariant()))
            .ToList();

        if (skills.Count > MaxSkills)
        {
            throw new BadRequestException($"You can add at most {MaxSkills} {label}.");
        }

        if (skills.Any(x => x.Name.Length > SkillMaxLength))
        {
            throw new BadRequestException($"Each skill can be at most {SkillMaxLength} characters.");
        }

        return skills;
    }
}
