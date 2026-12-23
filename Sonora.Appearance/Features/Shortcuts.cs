using Sonora.Appearance.Localization;
namespace Sonora.Appearance.Features;

/// <summary>One thing a keyboard shortcut can do, with the keys it uses out of the box.</summary>
public sealed record ShortcutAction(string Id, string Default)
{
    /// <summary>What the action is called, in the language in use.</summary>
    public string Label => Loc.T("shortcut." + Id);
}

/// <summary>
/// The keyboard map. Gestures are plain strings ("Ctrl+Q") so this stays free of any UI framework: the
/// window builds the same string from the key it just received and asks which action it belongs to.
/// </summary>
public sealed class Shortcuts
{
    /// <summary>Every action that can be rebound, in the order the settings page lists them.</summary>
    public static readonly ShortcutAction[] Actions =
    [
        new("playPause", "Space"),
        new("next", "Ctrl+Right"),
        new("previous", "Ctrl+Left"),
        new("volumeUp", "Ctrl+Up"),
        new("volumeDown", "Ctrl+Down"),
        new("shuffle", "Ctrl+S"),
        new("repeat", "Ctrl+R"),
        new("queue", "Ctrl+Q"),
        new("lyrics", "Ctrl+P"),
        new("search", "Ctrl+L"),
        new("filter", "Ctrl+F"),
        new("miniPlayer", "Ctrl+M"),
        new("fullScreen", "F11"),
    ];

    /// <summary>Gestures the user changed; anything absent keeps its default.</summary>
    public Dictionary<string, string> Bindings { get; set; } = [];

    /// <summary>
    /// The gesture for an action: the one it was given, the default when it was never changed, and
    /// nothing at all when it was deliberately unbound (an empty binding, not a missing one).
    /// </summary>
    public string Gesture(string actionId)
    {
        if (Bindings.TryGetValue(actionId, out var custom)) return custom;
        return Actions.FirstOrDefault(a => a.Id == actionId)?.Default ?? "";
    }

    /// <summary>The action a gesture triggers, or null when nothing is bound to it.</summary>
    public string? ActionFor(string? gesture)
    {
        var g = Normalize(gesture);
        if (g.Length == 0) return null;
        foreach (var action in Actions)
            if (Gesture(action.Id) == g) return action.Id;
        return null;
    }

    /// <summary>Binds a gesture, taking it away from whatever held it: two actions never share one.</summary>
    public void Bind(string actionId, string? gesture)
    {
        var g = Normalize(gesture);
        if (g.Length == 0) { Reset(actionId); return; }

        foreach (var other in Actions)
            if (other.Id != actionId && Gesture(other.Id) == g)
                Bindings[other.Id] = ""; // unbound rather than left on a key it no longer owns
        Bindings[actionId] = g;
    }

    /// <summary>Puts one action back on its default gesture.</summary>
    public void Reset(string actionId) => Bindings.Remove(actionId);

    /// <summary>Puts every action back on its default.</summary>
    public void ResetAll() => Bindings.Clear();

    /// <summary>True when the action no longer runs on any key.</summary>
    public bool IsUnbound(string actionId) =>
        Bindings.TryGetValue(actionId, out var g) && g.Length == 0;

    /// <summary>
    /// "ctrl + q" and "CTRL+Q" are the same gesture: modifiers come first, in a fixed order, then the key.
    /// An empty or modifier-only gesture normalises to nothing.
    /// </summary>
    public static string Normalize(string? gesture)
    {
        if (string.IsNullOrWhiteSpace(gesture)) return "";
        var parts = gesture.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        bool ctrl = false, shift = false, alt = false;
        string key = "";
        foreach (var raw in parts)
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl" or "control": ctrl = true; break;
                case "shift": shift = true; break;
                case "alt": alt = true; break;
                default: key = Capitalise(raw); break;
            }
        }
        if (key.Length == 0) return "";

        var text = "";
        if (ctrl) text += "Ctrl+";
        if (alt) text += "Alt+";
        if (shift) text += "Shift+";
        return text + key;
    }

    /// <summary>Builds the gesture string the map is keyed by, from the modifiers and key of a key press.</summary>
    public static string Build(bool ctrl, bool alt, bool shift, string keyName) =>
        Normalize((ctrl ? "Ctrl+" : "") + (alt ? "Alt+" : "") + (shift ? "Shift+" : "") + keyName);

    /// <summary>
    /// True for a gesture a text box needs for itself: typing (capitals and AltGr characters included), moving and
    /// selecting by word, erasing by word, and the clipboard. Such a gesture is not a shortcut while text is edited.
    /// </summary>
    public static bool EditsText(string? gesture)
    {
        var g = Normalize(gesture);
        if (g.Length == 0) return false;
        var key = g[(g.LastIndexOf('+') + 1)..];
        bool ctrl = g.StartsWith("Ctrl+", StringComparison.Ordinal), alt = g.Contains("Alt+", StringComparison.Ordinal);
        if (ctrl && alt) return true; // AltGr
        if (alt) return false;
        if (ctrl)
            return key is "Left" or "Right" or "Home" or "End" or "Back" or "Delete" or "Insert"
                or "A" or "C" or "V" or "X" or "Y" or "Z";
        return !(key.Length > 1 && key[0] == 'F' && key[1..].All(char.IsAsciiDigit)); // F1 to F24 type nothing
    }

    /// <summary>Removes bindings for actions that no longer exist, and normalises what is left.</summary>
    public void Repair()
    {
        var known = Actions.Select(a => a.Id).ToHashSet(StringComparer.Ordinal);
        Bindings = (Bindings ?? [])
            .Where(b => known.Contains(b.Key))
            .ToDictionary(b => b.Key, b => Normalize(b.Value), StringComparer.Ordinal);
    }

    static string Capitalise(string text) =>
        text.Length == 1 ? text.ToUpperInvariant() : char.ToUpperInvariant(text[0]) + text[1..];
}
