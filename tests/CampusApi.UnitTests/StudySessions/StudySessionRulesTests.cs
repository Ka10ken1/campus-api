using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Features.StudySessions.Shared;

namespace CampusApi.UnitTests.StudySessions;

public class StudySessionRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Start = Now.AddDays(1);
    private static readonly DateTimeOffset End = Start.AddHours(2);

    private static StudySessionRules.ValidatedSession Validate(
        string? title = "Algorithms",
        string? location = "Library",
        string? onlineUrl = null,
        DateTimeOffset? startsAt = null,
        DateTimeOffset? endsAt = null)
    {
        return StudySessionRules.Validate(title, location, onlineUrl, startsAt ?? Start, endsAt ?? End, Now);
    }

    [Fact]
    public void Trims_the_title_and_the_location()
    {
        var session = Validate(title: "  Algorithms  ", location: "  Library  ");

        Assert.Equal("Algorithms", session.Title);
        Assert.Equal("Library", session.Location);
    }

    [Fact]
    public void Treats_a_blank_location_as_missing_when_there_is_a_link()
    {
        var session = Validate(location: "   ", onlineUrl: "https://meet.example.com/room");

        Assert.Null(session.Location);
        Assert.Equal("https://meet.example.com/room", session.OnlineUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_a_missing_title(string? title)
    {
        Assert.Throws<BadRequestException>(() => Validate(title: title));
    }

    [Fact]
    public void Rejects_a_title_over_the_limit()
    {
        var title = new string('a', StudySessionLimits.TitleMaxLength + 1);

        Assert.Throws<BadRequestException>(() => Validate(title: title));
    }

    [Fact]
    public void Accepts_a_title_at_the_limit()
    {
        var title = new string('a', StudySessionLimits.TitleMaxLength);

        Assert.Equal(title, Validate(title: title).Title);
    }

    [Fact]
    public void Rejects_a_session_with_neither_location_nor_link()
    {
        Assert.Throws<BadRequestException>(() => Validate(location: null, onlineUrl: null));
    }

    [Theory]
    [InlineData("http://meet.example.com")]
    [InlineData("ftp://meet.example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("not a url")]
    [InlineData("https://user:password@meet.example.com")]
    public void Rejects_a_link_that_is_not_a_plain_https_url(string link)
    {
        Assert.Throws<BadRequestException>(() => Validate(onlineUrl: link));
    }

    [Fact]
    public void Rejects_a_session_that_starts_in_the_past()
    {
        Assert.Throws<BadRequestException>(() => Validate(startsAt: Now.AddMinutes(-1), endsAt: End));
    }

    [Fact]
    public void Rejects_a_session_that_starts_right_now()
    {
        Assert.Throws<BadRequestException>(() => Validate(startsAt: Now, endsAt: End));
    }

    [Fact]
    public void Rejects_an_end_that_is_not_after_the_start()
    {
        Assert.Throws<BadRequestException>(() => Validate(startsAt: Start, endsAt: Start));
    }

    [Fact]
    public void Rejects_a_session_longer_than_the_limit()
    {
        Assert.Throws<BadRequestException>(() => Validate(startsAt: Start, endsAt: Start + StudySessionLimits.MaxDuration + TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void Accepts_a_session_exactly_as_long_as_the_limit()
    {
        var session = Validate(startsAt: Start, endsAt: Start + StudySessionLimits.MaxDuration);

        Assert.Equal(StudySessionLimits.MaxDuration, session.EndsAt - session.StartsAt);
    }

    [Fact]
    public void Converts_the_times_to_utc()
    {
        var start = new DateTimeOffset(2026, 11, 11, 15, 0, 0, TimeSpan.FromHours(4));
        var session = Validate(startsAt: start, endsAt: start.AddHours(1));

        Assert.Equal(TimeSpan.Zero, session.StartsAt.Offset);
        Assert.Equal(start.UtcDateTime, session.StartsAt.UtcDateTime);
    }
}
