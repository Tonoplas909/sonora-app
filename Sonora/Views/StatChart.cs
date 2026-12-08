using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Sonora.Appearance.Features;
using Sonora.Appearance.Localization;
using Sonora.Appearance.Theming;

namespace Sonora.Views;

/// <summary>
/// Draws a ranked list as horizontal bars, as columns or as a pie with its legend (issue #31). Every colour is a
/// brush of the theme, bound by the page, so the charts follow the theme as it changes. The sums and the angles come
/// from <see cref="ChartMath"/>; this class only paints them. A trimmed label is shown in full in the tooltip.
/// </summary>
public sealed class StatChart : FrameworkElement
{
    const int MaxBars = 10, MaxColumns = 15;
    const double BarRow = 26, ColumnsHeight = 190, PieSize = 170, LegendRow = 24;

    static DependencyProperty Register<T>(string name, T defaultValue, bool affectsMeasure = false) =>
        DependencyProperty.Register(name, typeof(T), typeof(StatChart), new FrameworkPropertyMetadata(defaultValue,
            FrameworkPropertyMetadataOptions.AffectsRender | (affectsMeasure ? FrameworkPropertyMetadataOptions.AffectsMeasure : 0)));

    public static readonly DependencyProperty ItemsProperty = Register<IReadOnlyList<ChartSlice>?>(nameof(Items), null, true);
    public static readonly DependencyProperty KindProperty = Register(nameof(Kind), "bars", true);
    public static readonly DependencyProperty OtherLabelProperty = Register(nameof(OtherLabel), "", true);
    public static readonly DependencyProperty AccentProperty = Register<Brush?>(nameof(Accent), null);
    public static readonly DependencyProperty TextBrushProperty = Register<Brush?>(nameof(TextBrush), null);
    public static readonly DependencyProperty MutedBrushProperty = Register<Brush?>(nameof(MutedBrush), null);
    public static readonly DependencyProperty GapBrushProperty = Register<Brush?>(nameof(GapBrush), null);

    /// <summary>What to draw, biggest first (or in the order the chart should read, for years).</summary>
    public IReadOnlyList<ChartSlice>? Items { get => (IReadOnlyList<ChartSlice>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }

    /// <summary>"bars", "columns" or "pie".</summary>
    public string Kind { get => (string)GetValue(KindProperty); set => SetValue(KindProperty, value); }

    /// <summary>The name of the slice of a pie that adds up everything too small to have its own.</summary>
    public string OtherLabel { get => (string)GetValue(OtherLabelProperty); set => SetValue(OtherLabelProperty, value); }

    /// <summary>The theme's accent: the colour of every bar and column, and the first slice of a pie.</summary>
    public Brush? Accent { get => (Brush?)GetValue(AccentProperty); set => SetValue(AccentProperty, value); }
    public Brush? TextBrush { get => (Brush?)GetValue(TextBrushProperty); set => SetValue(TextBrushProperty, value); }
    public Brush? MutedBrush { get => (Brush?)GetValue(MutedBrushProperty); set => SetValue(MutedBrushProperty, value); }

    /// <summary>The surface the chart is on: the thin line between two slices of a pie.</summary>
    public Brush? GapBrush { get => (Brush?)GetValue(GapBrushProperty); set => SetValue(GapBrushProperty, value); }

    protected override Size MeasureOverride(Size available)
    {
        var width = double.IsInfinity(available.Width) ? 480 : available.Width;
        var count = Items?.Count ?? 0;
        var height = count == 0 ? 0 : Kind switch
        {
            "columns" => ColumnsHeight,
            "pie" => Math.Max(PieSize, Math.Min(count, ChartMath.MaxPieSlices) * LegendRow),
            _ => Math.Min(count, MaxBars) * BarRow,
        };
        return new Size(width, height);
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (Items is not { Count: > 0 } items || ActualWidth <= 0) return;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight)); // so the whole chart takes the pointer
        switch (Kind)
        {
            case "columns": Columns(dc, items); break;
            case "pie": Pie(dc, items); break;
            default: Bars(dc, items); break;
        }
    }

    // ---------------- bars ----------------

    double LabelWidth => Math.Min(220, ActualWidth * 0.38);
    const double ValueWidth = 64;

    void Bars(DrawingContext dc, IReadOnlyList<ChartSlice> all)
    {
        var rows = all.Take(MaxBars).ToList();
        var shares = ChartMath.Shares(rows);
        var barX = LabelWidth + 10;
        var barMax = Math.Max(0, ActualWidth - barX - ValueWidth);
        for (int i = 0; i < rows.Count; i++)
        {
            var y = i * BarRow;
            var label = Format(rows[i].Label, 12, TextBrush, LabelWidth);
            dc.DrawText(label, new Point(0, y + (BarRow - label.Height) / 2));
            var width = Math.Max(2, shares[i] * barMax);
            dc.DrawRoundedRectangle(Accent, null, new Rect(barX, y + 6, width, BarRow - 12), 2, 2);
            var value = Format(Number(rows[i].Value), 11, MutedBrush, ValueWidth - 8);
            dc.DrawText(value, new Point(barX + width + 8, y + (BarRow - value.Height) / 2));
        }
    }

    // ---------------- columns ----------------

    void Columns(DrawingContext dc, IReadOnlyList<ChartSlice> all)
    {
        var cols = all.Take(MaxColumns).ToList();
        var shares = ChartMath.Shares(cols);
        const double labelBand = 34, valueBand = 16;
        var plot = Math.Max(0, ActualHeight - labelBand - valueBand);
        var slot = ActualWidth / cols.Count;
        var width = Math.Min(48, slot * 0.7);
        for (int i = 0; i < cols.Count; i++)
        {
            var x = i * slot + (slot - width) / 2;
            var height = Math.Max(2, shares[i] * plot);
            dc.DrawRoundedRectangle(Accent, null, new Rect(x, valueBand + plot - height, width, height), 2, 2);

            if (slot >= 26)
            {
                var value = Format(Number(cols[i].Value), 10, MutedBrush, slot, TextAlignment.Center);
                dc.DrawText(value, new Point(i * slot, valueBand + plot - height - value.Height - 2));
            }
            var label = Format(cols[i].Label, 10, TextBrush, slot - 2, TextAlignment.Center);
            dc.DrawText(label, new Point(i * slot + 1, ActualHeight - labelBand + 6));
        }
    }

    // ---------------- pie ----------------

    void Pie(DrawingContext dc, IReadOnlyList<ChartSlice> all)
    {
        var slices = ChartMath.Largest(all.ToList(), ChartMath.MaxPieSlices, OtherLabel);
        var angles = ChartMath.Angles(slices);
        if (angles.Count == 0) return;
        var colors = ChartMath.Palette(AccentColor(), slices.Count).Select(Solid).ToList();
        var size = Math.Min(PieSize, ActualHeight);
        var center = new Point(size / 2, ActualHeight / 2);
        var radius = size / 2 - 1;
        var gap = new Pen(GapBrush ?? Brushes.Black, 1.5);

        for (int i = 0; i < slices.Count; i++)
        {
            var (start, sweep) = angles[i];
            if (sweep <= 0) continue;
            if (sweep >= 359.99) { dc.DrawEllipse(colors[i], gap, center, radius, radius); continue; }
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(center, true, true);
                ctx.LineTo(OnCircle(center, radius, start), true, false);
                ctx.ArcTo(OnCircle(center, radius, start + sweep), new Size(radius, radius), 0, sweep > 180, SweepDirection.Clockwise, true, false);
            }
            geometry.Freeze();
            dc.DrawGeometry(colors[i], gap, geometry);
        }

        // The legend: a dot in the slice's colour, its name, and its share.
        var total = slices.Sum(s => s.Value);
        var x0 = size + 24;
        var top = (ActualHeight - slices.Count * LegendRow) / 2;
        for (int i = 0; i < slices.Count; i++)
        {
            var y = top + i * LegendRow;
            dc.DrawRoundedRectangle(colors[i], null, new Rect(x0, y + LegendRow / 2 - 5, 10, 10), 2, 2);
            var name = Format(slices[i].Label, 12, TextBrush, Math.Max(40, ActualWidth - x0 - 14 - 52));
            dc.DrawText(name, new Point(x0 + 18, y + (LegendRow - name.Height) / 2));
            var share = Format((slices[i].Value / total).ToString("P0", Loc.Culture), 11, MutedBrush, 48, TextAlignment.Right);
            dc.DrawText(share, new Point(ActualWidth - 48, y + (LegendRow - share.Height) / 2));
        }
    }

    static Point OnCircle(Point center, double radius, double degrees)
    {
        var radians = degrees * Math.PI / 180; // from the top, clockwise
        return new Point(center.X + radius * Math.Sin(radians), center.Y - radius * Math.Cos(radians));
    }

    Argb AccentColor() => (Accent as SolidColorBrush)?.Color is { } c ? new Argb(c.A, c.R, c.G, c.B) : new Argb(255, 100, 140, 220);

    static Brush Solid(Argb c)
    {
        var brush = new SolidColorBrush(Color.FromArgb(c.A, c.R, c.G, c.B));
        brush.Freeze();
        return brush;
    }

    // ---------------- tooltip ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        ToolTip = Items is { } items && IndexAt(e.GetPosition(this), items) is { } i
            ? $"{items[i].Label} — {Number(items[i].Value)}"
            : null;
    }

    /// <summary>The item under the pointer, for the bars and the columns; a pie says it all in its legend.</summary>
    int? IndexAt(Point p, IReadOnlyList<ChartSlice> items)
    {
        int index = Kind switch
        {
            "columns" => (int)(p.X / (ActualWidth / Math.Min(items.Count, MaxColumns))),
            "pie" => -1,
            _ => (int)(p.Y / BarRow),
        };
        return index >= 0 && index < Math.Min(items.Count, Kind == "columns" ? MaxColumns : MaxBars) ? index : null;
    }

    // ---------------- text ----------------

    static string Number(double value) => ((long)Math.Round(value)).ToString("N0", Loc.Culture);

    FormattedText Format(string text, double size, Brush? brush, double maxWidth, TextAlignment alignment = TextAlignment.Left) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection, new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            size, brush ?? Brushes.Gray, VisualTreeHelper.GetDpi(this).PixelsPerDip)
        {
            MaxTextWidth = Math.Max(1, maxWidth),
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis,
            TextAlignment = alignment,
        };
}
