namespace CampusApi.Data.Entities.Universities;

public class UniversityDomain
{
    public Guid Id { get; set; }

    public Guid UniversityId { get; set; }
    public University? University { get; set; }

    public required string Domain { get; set; }
    public bool IsActive { get; set; }
}
