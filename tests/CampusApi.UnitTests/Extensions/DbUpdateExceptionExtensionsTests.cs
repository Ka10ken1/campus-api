using CampusApi.Api.Common.Extensions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CampusApi.UnitTests.Extensions;

public class DbUpdateExceptionExtensionsTests
{
    private static DbUpdateException Wrapping(Exception? inner) => new("save failed", inner);

    [Fact]
    public void Recognizes_a_unique_violation()
    {
        var inner = new PostgresException("duplicate key", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation);

        Assert.True(Wrapping(inner).IsUniqueViolation());
    }

    [Fact]
    public void Ignores_other_database_errors()
    {
        var inner = new PostgresException("fk", "ERROR", "ERROR", PostgresErrorCodes.ForeignKeyViolation);

        Assert.False(Wrapping(inner).IsUniqueViolation());
    }

    [Fact]
    public void Ignores_errors_that_are_not_from_postgres()
    {
        Assert.False(Wrapping(new InvalidOperationException()).IsUniqueViolation());
    }

    [Fact]
    public void Ignores_an_update_exception_without_an_inner_exception()
    {
        Assert.False(Wrapping(null).IsUniqueViolation());
    }
}
