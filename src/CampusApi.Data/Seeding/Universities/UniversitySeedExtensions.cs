using CampusApi.Data.Entities.Universities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetTopologySuite.Geometries;

namespace CampusApi.Data.Seeding.Universities;

public static class UniversitySeedExtensions
{
    private const int Wgs84 = 4326;

    public static EntityTypeBuilder<University> SeedUniversities(this EntityTypeBuilder<University> builder)
    {
        // Main campus coordinates, taken from OpenStreetMap.
        builder.HasData(
            new University { Id = SeedIds.GtuId, Name = "Georgian Technical University", Country = "Georgia", City = "Tbilisi", Location = Location(41.71642, 44.77730), IsActive = true },
            new University { Id = SeedIds.IliaId, Name = "Ilia State University", Country = "Georgia", City = "Tbilisi", Location = Location(41.71248, 44.74910), IsActive = true },
            new University { Id = SeedIds.TsuId, Name = "Tbilisi State University", Country = "Georgia", City = "Tbilisi", Location = Location(41.70995, 44.77844), IsActive = true },
            new University { Id = SeedIds.CaucasusId, Name = "Caucasus University", Country = "Georgia", City = "Tbilisi", Location = Location(41.70702, 44.81046), IsActive = true },
            new University { Id = SeedIds.KiuId, Name = "Kutaisi International University", Country = "Georgia", City = "Kutaisi", Location = Location(42.20849, 42.71444), IsActive = true },
            new University { Id = SeedIds.AtsuId, Name = "Akaki Tsereteli State University", Country = "Georgia", City = "Kutaisi", Location = Location(42.26437, 42.71022), IsActive = true });

        return builder;
    }

    private static Point Location(double latitude, double longitude) => new(longitude, latitude) { SRID = Wgs84 };
}
