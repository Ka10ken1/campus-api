using CampusApi.Data.Enums.Users;


namespace CampusApi.Data.Entities.Users;

public class UserSkill
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid SkillId { get; set; }
    public Skill? Skill { get; set; }

    public SkillKindEnum Kind { get; set; }
}
