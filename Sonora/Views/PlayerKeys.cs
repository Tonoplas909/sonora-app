using System.Windows.Input;
using Sonora.Appearance.Features;
using Sonora.ViewModels;

namespace Sonora.Views;

/// <summary>The user's keyboard map, as every window that controls the player reads it.</summary>
static class PlayerKeys
{
    /// <summary>The key just pressed with its modifiers, written the way the keyboard map is ("Ctrl+Q").</summary>
    public static string Gesture(Key key) => Shortcuts.Build(
        Keyboard.Modifiers.HasFlag(ModifierKeys.Control),
        Keyboard.Modifiers.HasFlag(ModifierKeys.Alt),
        Keyboard.Modifiers.HasFlag(ModifierKeys.Shift),
        key.ToString());

    /// <summary>The key of an event; Windows reports the ones pressed with Alt, and F10, as "System".</summary>
    public static Key KeyOf(KeyEventArgs e) => e.Key == Key.System ? e.SystemKey : e.Key;

    /// <summary>Runs an action that means the same in every window. Returns false for the ones a window handles itself.</summary>
    public static bool Run(MainViewModel vm, string? action, bool repeated)
    {
        var p = vm.Player;
        switch (action)
        {
            case "playPause": vm.TogglePlayCommand.Execute(null); return true;
            case "next": if (!repeated) p.Next(); return true; // a key held a moment too long is one skip, not several
            case "previous": if (!repeated) p.Previous(); return true;
            case "volumeUp": p.Volume += 10; return true;
            case "volumeDown": p.Volume -= 10; return true;
            case "shuffle": vm.ToggleShuffleCommand.Execute(null); return true;
            case "repeat": vm.CycleRepeatCommand.Execute(null); return true;
            default: return false;
        }
    }
}
