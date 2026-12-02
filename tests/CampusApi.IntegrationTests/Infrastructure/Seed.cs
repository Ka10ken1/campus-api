using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Enums.ServiceTiers;
using CampusApi.Data.Enums.Universities;
using NetTopologySuite.Geometries;

namespace CampusApi.IntegrationTests.Infrastructure;

public static class Seed
{
    public static async Task<(University University, string Domain)> UniversityAsync(ApiFixture api, Point? location = null)
    {
        var domain = $"uni{Guid.NewGuid():N}.edu";

        var university = new University
        {
            Id = Guid.NewGuid(),
            Name = $"University {domain}",
            Country = "Georgia",
            City = "Tbilisi",
            Location = location ?? new Point(44.8, 41.7) { SRID = 4326 },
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

    public static async Task<Enrollment> EnrollmentAsync(ApiFixture api, TestUser user, University university, FieldOfStudy fieldOfStudy)
    {
        var universityEmail = await VerifiedEmailAsync(api, user, university);

        var enrollment = new Enrollment
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            UniversityId = university.Id,
            UniversityEmailId = universityEmail.Id,
            FieldOfStudyId = fieldOfStudy.Id,
            DegreeLevel = DegreeLevelEnum.Bachelor,
            StartYear = 2024
        };

        await api.UseDbAsync(async db =>
        {
            db.Enrollments.Add(enrollment);
            await db.SaveChangesAsync();
        });

        return enrollment;
    }

    public static async Task ProAsync(ApiFixture api, TestUser user, DateTimeOffset? endsAt = null)
    {
        await api.UseDbAsync(async db =>
        {
            db.ServiceTierGrants.Add(new ServiceTierGrant
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                ServiceTierId = ServiceTierEnum.Pro,
                Source = ServiceTierGrantSourceEnum.Admin,
                StartsAt = DateTimeOffset.UtcNow.AddMinutes(-1),
                EndsAt = endsAt,
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        });
    }

    public static async Task FeatureUsagesAsync(ApiFixture api, TestUser user, FeatureEnum feature, int count, DateTimeOffset occurredAt)
    {
        await api.UseDbAsync(async db =>
        {
            db.FeatureUsages.AddRange(Enumerable.Range(0, count).Select(_ => new FeatureUsage
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                FeatureId = feature,
                OccurredAt = occurredAt
            }));
            await db.SaveChangesAsync();
        });
    }
}
