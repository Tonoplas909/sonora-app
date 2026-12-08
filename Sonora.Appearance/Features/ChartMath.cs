using System.Globalization;
using Sonora.Appearance.Theming;

namespace Sonora.Appearance.Features;

/// <summary>One value of a chart: what it is called and how much of it there is.</summary>
public sealed record ChartSlice(string Label, double Value);

/// <summary>
/// The arithmetic behind the statistics charts, kept apart from the drawing so it can be tested: how a long list is
/// cut down to what a chart can show, how a pie divides its circle, and how release years are grouped.
/// </summary>
public static class ChartMath
{
    /// <summary>How the statistics are drawn: a plain list, horizontal bars, columns, or a pie.</summary>
    public static readonly string[] Kinds = ["list", "bars", "columns", "pie"];

    /// <summary>A pie with more slices than this is unreadable: the smallest ones are folded into one.</summary>
    public const int MaxPieSlices = 8;

    /// <summary>The release years of a listening history are shown one by one up to this many, in decades beyond.</summary>
    public const int MaxYearBuckets = 15;

    /// <summary>
    /// At most <paramref name="max"/> slices, the largest first, with everything that did not fit added up into a last
    /// one called <paramref name="otherLabel"/>. A list that already fits is returned as it is, in its own order.
    /// </summary>
    public static List<ChartSlice> Largest(IReadOnlyList<ChartSlice> slices, int max, string otherLabel)
    {
        var positive = slices.Where(s => s.Value > 0).ToList();
        if (positive.Count <= max) return positive;
        var ordered = positive.OrderByDescending(s => s.Value).ToList();
        var kept = ordered.Take(max - 1).ToList();
        kept.Add(new ChartSlice(otherLabel, ordered.Skip(max - 1).Sum(s => s.Value)));
        return kept;
    }

    /// <summary>
    /// Where each slice of a pie starts and how far it goes, in degrees clockwise from the top, so that together they
    /// make the whole circle. Nothing to divide (no slices, or no value) gives no angles.
    /// </summary>
    public static List<(double Start, double Sweep)> Angles(IReadOnlyList<ChartSlice> slices)
    {
        var total = slices.Sum(s => Math.Max(0, s.Value));
        var angles = new List<(double, double)>();
        if (total <= 0) return angles;
        double start = 0;
        foreach (var s in slices)
        {
            var sweep = Math.Max(0, s.Value) / total * 360;
            angles.Add((start, sweep));
            start += sweep;
        }
        return angles;
    }

    /// <summary>Each value as a share of the biggest one, from 0 to 1 (all zero when there is nothing above zero).</summary>
    public static List<double> Shares(IReadOnlyList<ChartSlice> slices)
    {
        var peak = slices.Count == 0 ? 0 : slices.Max(s => s.Value);
        return slices.Select(s => peak > 0 ? Math.Clamp(s.Value / peak, 0, 1) : 0).ToList();
    }

    /// <summary>
    /// The listens by release year, oldest first: every year with listens when there are few of them, otherwise
    /// grouped by decade ("1990s"), since a column for each of eighty years says less than eight.
    /// </summary>
    public static List<ChartSlice> Eras(IEnumerable<LbYear> years)
    {
        var listed = years.Where(y => y.Year > 0 && y.Listens > 0).GroupBy(y => y.Year).OrderBy(g => g.Key)
            .Select(g => (Year: g.Key, Listens: g.Sum(y => y.Listens))).ToList();
        if (listed.Count <= MaxYearBuckets)
            return listed.Select(y => new ChartSlice(y.Year.ToString(CultureInfo.InvariantCulture), y.Listens)).ToList();
        return listed.GroupBy(y => y.Year / 10 * 10).OrderBy(g => g.Key)
            .Select(g => new ChartSlice($"{g.Key}s", g.Sum(y => y.Listens))).ToList();
    }

    /// <summary>
    /// <paramref name="count"/> colours that go together and with the theme: the first is the accent itself, the others
    /// turn its hue by the golden angle (so neighbours never look alike, however many there are) at a saturation and
    /// lightness that stay readable on both a dark and a light surface.
    /// </summary>
    public static List<Argb> Palette(Argb accent, int count)
    {
        var (hue, saturation, lightness) = accent.ToHsl();
        saturation = Math.Clamp(saturation, 0.45, 0.85);
        lightness = Math.Clamp(lightness, 0.45, 0.65);
        var colors = new List<Argb>(count);
        for (int i = 0; i < count; i++)
            colors.Add(i == 0 ? accent : Argb.FromHsl(hue + i * 137.508, saturation, lightness));
        return colors;
    }
}
