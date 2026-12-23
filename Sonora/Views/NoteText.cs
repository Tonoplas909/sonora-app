using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Sonora.Views;

/// <summary><c>v:NoteText.Source</c> on a TextBlock: shows a line of the patch notes with its **bold**, *italic* and `code`.</summary>
public static partial class NoteText
{
    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.RegisterAttached("Source", typeof(string), typeof(NoteText), new PropertyMetadata(null, (d, e) =>
        {
            var inlines = ((TextBlock)d).Inlines;
            inlines.Clear();
            var text = (string?)e.NewValue ?? "";
            var at = 0;
            foreach (Match m in Marks().Matches(text))
            {
                if (m.Index > at) inlines.Add(new Run(text[at..m.Index]));
                inlines.Add(m.Groups[1].Success ? new Run(m.Groups[1].Value) { FontWeight = FontWeights.SemiBold }
                    : m.Groups[2].Success ? new Run(m.Groups[2].Value) { FontStyle = FontStyles.Italic }
                    : new Run(m.Groups[3].Value) { FontWeight = FontWeights.SemiBold }); // code: only key names here
                at = m.Index + m.Length;
            }
            if (at < text.Length) inlines.Add(new Run(text[at..]));
        }));
    public static string? GetSource(DependencyObject d) => (string?)d.GetValue(SourceProperty);
    public static void SetSource(DependencyObject d, string? value) => d.SetValue(SourceProperty, value);

    [GeneratedRegex(@"\*\*(.+?)\*\*|\*(.+?)\*|`(.+?)`")]
    private static partial Regex Marks();
}
