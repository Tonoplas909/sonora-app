using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Sonora.Appearance.Features;
using Sonora.Appearance.Localization;
using Sonora.Services;

namespace Sonora.Views;

/// <summary>A playlist the tracks can be added to: its name, what to write under it, its cover, and what choosing it does.</summary>
public sealed record PlaylistChoice(string Name, string Subtitle, string? ArtPath, Action Pick);

/// <summary>
/// The "Add to playlist" list (issue #30): a search box over a scrollable list of playlists, with "New playlist" on
/// top, like the one in Spotify. A menu cannot hold a text box that takes the keyboard, so it is a small window that
/// opens at the pointer and closes as soon as something is chosen or the user goes elsewhere.
/// </summary>
static class PlaylistPicker
{
    const double Width = 300, Height = 380;

    public static void Show(Window owner, string newLabel, Action onNew, IReadOnlyList<PlaylistChoice> choices)
    {
        var w = new Window
        {
            Owner = owner,
            Width = Width,
            Height = Height,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = true,
            Opacity = 0, // shown once it is at the pointer, not where Windows first puts it
        };
        w.SetResourceReference(Window.BackgroundProperty, "Brush.Surface");
        w.SetResourceReference(Window.ForegroundProperty, "Brush.TextPrimary");

        var search = new TextBox { Margin = new Thickness(12, 12, 12, 8), VerticalContentAlignment = VerticalAlignment.Center, ToolTip = Loc.T("playlist.search") };
        var hint = new TextBlock { Text = Loc.T("playlist.search"), IsHitTestVisible = false, Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        var searchBox = new Grid();
        searchBox.Children.Add(search);
        searchBox.Children.Add(hint);

        var create = new Button { Content = "+  " + newLabel, Margin = new Thickness(12, 0, 12, 8), HorizontalContentAlignment = HorizontalAlignment.Left };
        create.SetResourceReference(FrameworkElement.StyleProperty, "PillOutline");
        create.Click += (_, _) => { w.Close(); onNew(); };

        var list = new ListBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        ScrollViewer.SetCanContentScroll(list, false); // pixel scrolling, like every list in Sonora
        var none = new TextBlock { Text = Loc.T("playlist.none_found"), Margin = new Thickness(16, 8, 16, 0), Visibility = Visibility.Collapsed };
        none.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextSecondary");

        void Refresh()
        {
            var shown = SearchRank.Filter(choices, search.Text, c => c.Name);
            list.Items.Clear();
            foreach (var c in shown) list.Items.Add(new ListBoxItem { Content = Row(c), Tag = c });
            list.SelectedIndex = shown.Count > 0 && search.Text.Length > 0 ? 0 : -1;
            none.Visibility = shown.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            hint.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        search.TextChanged += (_, _) => Refresh();

        void Choose(PlaylistChoice? c)
        {
            if (c == null) return;
            w.Close();
            c.Pick();
        }
        list.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (ItemsControl.ContainerFromElement(list, (DependencyObject)e.OriginalSource) is ListBoxItem { Tag: PlaylistChoice c }) Choose(c);
        };
        w.PreviewKeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case Key.Escape: w.Close(); e.Handled = true; break;
                case Key.Enter: Choose((list.SelectedItem as ListBoxItem)?.Tag as PlaylistChoice); e.Handled = true; break;
                case Key.Down or Key.Up when list.Items.Count > 0:
                    var next = Math.Clamp(list.SelectedIndex + (e.Key == Key.Down ? 1 : -1), 0, list.Items.Count - 1);
                    list.SelectedIndex = next;
                    list.ScrollIntoView(list.Items[next]);
                    e.Handled = true; // the arrows move the list, the text box keeps the focus
                    break;
            }
        };

        var top = new StackPanel();
        top.Children.Add(searchBox);
        top.Children.Add(create);
        var root = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        root.Children.Add(top);
        var body = new Grid();
        body.Children.Add(list);
        body.Children.Add(none);
        root.Children.Add(body);
        var frame = new Border { BorderThickness = new Thickness(1), Child = root };
        frame.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        w.Content = frame;

        w.Loaded += (_, _) =>
        {
            ScreenTools.PlaceAtCursor(w);
            w.Opacity = 1;
            search.Focus();
            Refresh();
        };
        w.Deactivated += (_, _) => { if (w.IsVisible) w.Close(); };
        w.Show();
    }

    static UIElement Row(PlaylistChoice c)
    {
        var art = new Border { Width = 36, Height = 36, Margin = new Thickness(0, 0, 10, 0), ClipToBounds = true };
        art.SetResourceReference(Border.BackgroundProperty, "Brush.Hover");
        if (new ArtConverter().Convert(c.ArtPath, typeof(ImageSource), "72", null!) is ImageSource image)
            art.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };

        var name = new TextBlock { Text = c.Name, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        var sub = new TextBlock { Text = c.Subtitle, TextTrimming = TextTrimming.CharacterEllipsis };
        sub.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextSecondary");
        sub.SetResourceReference(TextBlock.FontSizeProperty, "Size.Text.Small");
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(name);
        text.Children.Add(sub);

        var row = new DockPanel { Margin = new Thickness(4, 2, 4, 2) };
        DockPanel.SetDock(art, Dock.Left);
        row.Children.Add(art);
        row.Children.Add(text);
        return row;
    }
}
