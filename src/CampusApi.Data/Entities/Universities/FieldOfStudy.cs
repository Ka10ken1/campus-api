namespace CampusApi.Data.Entities.Universities;

public class FieldOfStudy
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public bool IsActive { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; } = [];
}
