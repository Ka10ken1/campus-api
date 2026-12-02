using CampusApi.Data.Entities.Universities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Seeding.Universities;

public static class FieldOfStudySeedExtensions
{
    public static EntityTypeBuilder<FieldOfStudy> SeedFieldsOfStudy(this EntityTypeBuilder<FieldOfStudy> builder)
    {
        builder.HasData(
            new FieldOfStudy { Id = new("30000000-0000-0000-0000-000000000001"), Name = "Computer Science", IsActive = true },
            new FieldOfStudy { Id = new("30000000-0000-0000-0000-000000000002"), Name = "Engineering", IsActive = true },
            new FieldOfStudy { Id = new("30000000-0000-0000-0000-000000000003"), Name = "Business Administration", IsActive = true },
            new FieldOfStudy { Id = new("30000000-0000-0000-0000-000000000004"), Name = "Law", IsActive = true },
            new FieldOfStudy { Id = new("30000000-0000-0000-0000-000000000005"), Name = "Medicine", IsActive = true },
            new FieldOfStudy { Id = new("30000000-0000-0000-0000-000000000006"), Name = "Architecture", IsActive = true },
            new FieldOfStudy { Id = new("30000000-0000-0000-0000-000000000007"), Name = "International Relations", IsActive = true },
            new FieldOfStudy { Id = new("30000000-0000-0000-0000-000000000008"), Name = "Psychology", IsActive = true });

        return builder;
    }
}
