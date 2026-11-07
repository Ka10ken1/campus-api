using NetTopologySuite.Geometries;

namespace CampusApi.Data.Entities.Universities;

public class University
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Country { get; set; }
    public required string City { get; set; }
    public required Point Location { get; set; }
    public bool IsActive { get; set; }

    public ICollection<UniversityDomain> Domains { get; set; } = [];
    public ICollection<UniversityEmail> UniversityEmails { get; set; } = [];
    public ICollection<Enrollment> Enrollments { get; set; } = [];
}
