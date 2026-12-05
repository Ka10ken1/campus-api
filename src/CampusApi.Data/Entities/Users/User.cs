using CampusApi.Data.Entities.Auth;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Enums.Users;

namespace CampusApi.Data.Entities.Users;

public class User
{
    public Guid Id { get; set; }

    public required string DisplayName { get; set; }

    public string? Email { get; set; }
    public bool EmailVerified { get; set; }

    public string? AvatarUrl { get; set; }

    public Guid MediaStoreId { get; set; }

    public Guid? AvatarFileId { get; set; }
    public FileObject? AvatarFile { get; set; }

    public string? Bio { get; set; }

    public List<string> Interests { get; set; } = [];

    public ProfileVisibilityEnum ProfileVisibility { get; set; }
    public MessagePermissionEnum MessagePermission { get; set; }

    public UserRoleEnum Role { get; set; }

    public UserStatusEnum StatusId { get; set; } = UserStatusEnum.Active;
    public UserStatus? Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<UserStatusHistory> StatusHistory { get; set; } = [];
    public ICollection<ExternalLogin> ExternalLogins { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
    public ICollection<UniversityEmail> UniversityEmails { get; set; } = [];
    public ICollection<Enrollment> Enrollments { get; set; } = [];
    public ICollection<UserSkill> Skills { get; set; } = [];
    public ICollection<ConversationParticipant> ConversationParticipants { get; set; } = [];
}
