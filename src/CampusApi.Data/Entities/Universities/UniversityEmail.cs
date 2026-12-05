using CampusApi.Data.Entities.Users;

namespace CampusApi.Data.Entities.Universities;

public class UniversityEmail
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid UniversityId { get; set; }
    public University? University { get; set; }

    public required string Email { get; set; }
    public required string NormalizedEmail { get; set; }

    public DateTimeOffset? VerifiedAt { get; set; }
    public string? VerificationCodeHash { get; set; }
    public int VerificationAttempts { get; set; }

    public DateTimeOffset? CodeExpiresAt { get; set; }

    public DateTimeOffset? LastSentAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; } = [];
}
