using CampusApi.Data.Entities.Universities;
using NetTopologySuite.Geometries;

namespace CampusApi.IntegrationTests.Infrastructure;

public static class Seed
{
    public static async Task<(University University, string Domain)> UniversityAsync(ApiFixture api)
    {
        var domain = $"uni{Guid.NewGuid():N}.edu";

        var university = new University
        {
            Id = Guid.NewGuid(),
            Name = $"University {domain}",
            Country = "Georgia",
            City = "Tbilisi",
            Location = new Point(44.8, 41.7) { SRID = 4326 },
            IsActive = true
        };

        await api.UseDbAsync(async db =>
        {
            db.Universities.Add(university);
            db.UniversityDomains.Add(new UniversityDomain { Id = Guid.NewGuid(), UniversityId = university.Id, Domain = domain, IsActive = true });
            await db.SaveChangesAsync();
        });

        return (university, domain);
    }

    public static async Task<FieldOfStudy> FieldOfStudyAsync(ApiFixture api)
    {
        var field = new FieldOfStudy { Id = Guid.NewGuid(), Name = $"Field {Guid.NewGuid():N}", IsActive = true };

        await api.UseDbAsync(async db =>
        {
            db.FieldsOfStudy.Add(field);
            await db.SaveChangesAsync();
        });

        return field;
    }

    public static async Task<UniversityEmail> VerifiedEmailAsync(ApiFixture api, TestUser user, University university)
    {
        var email = $"{Guid.NewGuid():N}@{university.Name.Replace("University ", string.Empty)}";

        var universityEmail = new UniversityEmail
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            UniversityId = university.Id,
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            VerifiedAt = DateTimeOffset.UtcNow
        };

        await api.UseDbAsync(async db =>
        {
            db.UniversityEmails.Add(universityEmail);
            await db.SaveChangesAsync();
        });

        return universityEmail;
    }
}
