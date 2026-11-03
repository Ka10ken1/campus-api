namespace CampusApi.Data.Entities;

public class Skill
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }

    public ICollection<UserSkill> UserSkills { get; set; } = [];
}
