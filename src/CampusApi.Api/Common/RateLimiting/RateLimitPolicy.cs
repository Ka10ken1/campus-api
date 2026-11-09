using CampusApi.Data.Entities.Universities;

namespace CampusApi.Api.Common.RateLimiting;

public enum RateLimitPolicy
{
    Auth,
    UniversityEmail,
    Scheduling,
    Reporting
}
