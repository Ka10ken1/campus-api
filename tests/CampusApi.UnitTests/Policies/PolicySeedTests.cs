using System.Text.RegularExpressions;
using CampusApi.Data.Entities.Policies;
using CampusApi.Data.Enums;
using CampusApi.UnitTests.Helpers;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace CampusApi.UnitTests.Policies;

public class PolicySeedTests
{
    private static List<Policy> SeededPolicies()
    {
        using var dbContext = TestDb.Create();

        return dbContext.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Policy))!
            .GetSeedData()
            .Select(x => new Policy
            {
                Id = (Guid)x[nameof(Policy.Id)]!,
                Type = (PolicyType)x[nameof(Policy.Type)]!,
                Version = (int)x[nameof(Policy.Version)]!,
                Content = (string)x[nameof(Policy.Content)]!,
                PublishedAt = (DateTimeOffset)x[nameof(Policy.PublishedAt)]!
            })
            .ToList();
    }

    [Fact]
    public void Every_policy_type_has_a_first_version()
    {
        var policies = SeededPolicies();

        Assert.All(Enum.GetValues<PolicyType>(), type => Assert.Contains(policies, x => x.Type == type && x.Version == 1));
    }

    [Fact(Skip = "Fill in the policy placeholders before launch.")]
    public void No_policy_still_contains_a_placeholder()
    {
        var placeholders = SeededPolicies()
            .SelectMany(x => Regex.Matches(x.Content, @"\[\[[A-Z_]+\]\]").Select(m => $"{x.Type} v{x.Version}: {m.Value}"))
            .Distinct()
            .ToList();

        Assert.True(placeholders.Count == 0, $"Fill in before publishing:\n{string.Join('\n', placeholders)}");
    }
}
