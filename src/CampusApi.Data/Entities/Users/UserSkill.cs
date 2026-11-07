using CampusApi.Data.Enums;

namespace CampusApi.Data.Entities.Users;

public class UserSkill
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid SkillId { get; set; }
    public Skill? Skill { get; set; }

    public SkillKind Kind { get; set; }
}
