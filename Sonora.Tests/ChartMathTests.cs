using Sonora.Appearance.Features;

namespace Sonora.Tests;

public class ChartMathTests
{
    static ChartSlice S(string label, double value) => new(label, value);

    [Fact]
    public void Largest_ALongListKeepsTheBiggestAndFoldsTheRestIntoOther()
    {
        var shown = ChartMath.Largest([S("a", 1), S("b", 50), S("c", 3), S("d", 20), S("e", 2)], 3, "Other");
        Assert.Equal(["b", "d", "Other"], shown.Select(s => s.Label));
        Assert.Equal([50, 20, 6], shown.Select(s => s.Value)); // 1 + 3 + 2
    }

    [Fact]
    public void Largest_AListThatFitsKeepsItsOrderAndDropsEmptyValues()
    {
        var shown = ChartMath.Largest([S("a", 1), S("zero", 0), S("b", 5)], 5, "Other");
        Assert.Equal(["a", "b"], shown.Select(s => s.Label));
    }

    [Fact]
    public void Angles_TogetherMakeTheWholeCircle()
    {
        var angles = ChartMath.Angles([S("a", 1), S("b", 1), S("c", 2)]);
        Assert.Equal([0, 90, 180], angles.Select(a => a.Start));
        Assert.Equal([90, 90, 180], angles.Select(a => a.Sweep));
        Assert.Equal(360, angles.Sum(a => a.Sweep), 6);
    }

    [Fact]
    public void Angles_NothingToDivideGivesNoAngles()
    {
        Assert.Empty(ChartMath.Angles([]));
        Assert.Empty(ChartMath.Angles([S("a", 0)]));
    }

    [Fact]
    public void Shares_AreRelativeToTheBiggestAndSafeWithoutOne()
    {
        Assert.Equal([1.0, 0.5, 0.0], ChartMath.Shares([S("a", 8), S("b", 4), S("c", 0)]));
        Assert.Equal([0.0], ChartMath.Shares([S("a", 0)]));
        Assert.Empty(ChartMath.Shares([]));
    }

    [Fact]
    public void Eras_AFewYearsAreShownOneByOneOldestFirst()
    {
        var eras = ChartMath.Eras([new LbYear(2001, 2), new LbYear(1999, 4), new LbYear(2001, 3)]);
        Assert.Equal(["1999", "2001"], eras.Select(e => e.Label));
        Assert.Equal([4, 5], eras.Select(e => e.Value));
    }

    [Fact]
    public void Eras_ManyYearsAreGroupedByDecade()
    {
        var years = Enumerable.Range(1960, 40).Select(y => new LbYear(y, 1)).ToList(); // forty years: too many columns
        var eras = ChartMath.Eras(years);
        Assert.Equal(["1960s", "1970s", "1980s", "1990s"], eras.Select(e => e.Label));
        Assert.All(eras, e => Assert.Equal(10, e.Value));
    }

    [Fact]
    public void Palette_StartsWithTheAccentAndGivesEverySliceItsOwnColour()
    {
        var accent = new Sonora.Appearance.Theming.Argb(255, 198, 241, 53);
        var colors = ChartMath.Palette(accent, 8);
        Assert.Equal(accent, colors[0]);
        Assert.Equal(8, colors.Distinct().Count());
        Assert.Empty(ChartMath.Palette(accent, 0));
    }
}
