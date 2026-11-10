using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.UnitTests.Helpers;

public static class TestDb
{
    public static CampusDbContext Create()
    {
        var options = new DbContextOptionsBuilder<CampusDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new CampusDbContext(options);
    }
}
