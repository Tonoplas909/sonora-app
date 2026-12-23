using Sonora.Appearance.Features;

namespace Sonora.Tests;

/// <summary>Issue #53: a liked local file takes its place by date among the liked Spotify songs.</summary>
public class LikedDatesTests
{
    [Fact]
    public void Backfill_KeepsKnownDates_AndEstimatesTheOthersFromTheFile()
    {
        var dates = new Dictionary<string, long> { ["new"] = 900 };
        LikedDates.Backfill(["new", "old"], dates, f => f == "old" ? 300 : 1);
        Assert.Equal(900, dates["new"]);
        Assert.Equal(300, dates["old"]);
    }

    [Fact]
    public void Backfill_NeverDatesAFileBeforeOneLikedEarlier()
    {
        var dates = new Dictionary<string, long>();
        LikedDates.Backfill(["last", "missing", "first"], dates, f => f switch { "last" => 100, "first" => 500, _ => 0 });
        Assert.Equal([500, 500, 500], new[] { dates["last"], dates["missing"], dates["first"] });
    }
}
