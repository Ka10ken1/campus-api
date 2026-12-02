using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Universities;

namespace CampusApi.Data.Entities.Universities;

public class Enrollment
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid UniversityId { get; set; }
    public University? University { get; set; }

    public Guid UniversityEmailId { get; set; }
    public UniversityEmail? UniversityEmail { get; set; }

    public Guid FieldOfStudyId { get; set; }
    public FieldOfStudy? FieldOfStudy { get; set; }

    public DegreeLevelEnum DegreeLevel { get; set; }

    public int StartYear { get; set; }
    public int? ExpectedGraduationYear { get; set; }

    public DateTimeOffset? EndedAt { get; set; }
}
