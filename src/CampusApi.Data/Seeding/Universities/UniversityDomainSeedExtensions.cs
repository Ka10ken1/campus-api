using CampusApi.Data.Entities.Universities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Seeding.Universities;

public static class UniversityDomainSeedExtensions
{
    public static EntityTypeBuilder<UniversityDomain> SeedUniversityDomains(this EntityTypeBuilder<UniversityDomain> builder)
    {
        builder.HasData(
            new UniversityDomain { Id = new("20000000-0000-0000-0000-000000000001"), UniversityId = SeedIds.GtuId, Domain = "gtu.ge", IsActive = true },
            new UniversityDomain { Id = new("20000000-0000-0000-0000-000000000002"), UniversityId = SeedIds.IliaId, Domain = "iliauni.edu.ge", IsActive = true },
            new UniversityDomain { Id = new("20000000-0000-0000-0000-000000000003"), UniversityId = SeedIds.TsuId, Domain = "tsu.ge", IsActive = true },
            new UniversityDomain { Id = new("20000000-0000-0000-0000-000000000004"), UniversityId = SeedIds.CaucasusId, Domain = "cu.edu.ge", IsActive = true },
            new UniversityDomain { Id = new("20000000-0000-0000-0000-000000000005"), UniversityId = SeedIds.KiuId, Domain = "kiu.edu.ge", IsActive = true },
            new UniversityDomain { Id = new("20000000-0000-0000-0000-000000000006"), UniversityId = SeedIds.AtsuId, Domain = "atsu.edu.ge", IsActive = true });

        return builder;
    }
}
