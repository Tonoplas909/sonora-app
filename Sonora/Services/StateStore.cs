using System.Text.Json;
using Sonora.Models;
using IOPath = System.IO.Path;

namespace Sonora.Services;

public static class StateStore
{
    /// <summary>
    /// Where everything Sonora keeps lives (settings, library, themes, caches, the Spotify session):
    /// %LOCALAPPDATA%\Sonora, or the folder named by the SONORA_DATA_DIR environment variable. The variable lets
    /// a developer try the app on a clean or demo profile without touching the real one.
    /// </summary>
    public static readonly string Dir =
        Environment.GetEnvironmentVariable("SONORA_DATA_DIR") is { Length: > 0 } custom
            ? IOPath.GetFullPath(custom)
            : IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sonora");

    static readonly string StateFile = IOPath.Combine(Dir, "state.json");
    static readonly string LibraryFile = IOPath.Combine(Dir, "library.json");
    static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

    /// <summary>The settings as they were one save earlier, for when the current file cannot be read.</summary>
    static readonly string StateBackup = StateFile + ".bak";
    static readonly object StateLock = new(); // startup reads the settings from two threads

    /// <summary>
    /// The settings, playlists and likes. A file that cannot be read is set aside, never overwritten, and the copy
    /// from the save before takes its place: starting over would lose every playlist.
    /// </summary>
    public static AppState LoadState()
    {
        lock (StateLock)
        {
            if (!File.Exists(StateFile)) return new AppState();
            if (Load<AppState>(StateFile) is { } state) return state;
            var backup = Load<AppState>(StateBackup);
            try
            {
                File.Move(StateFile, StateFile + ".damaged", overwrite: true);
                if (backup != null) File.Copy(StateBackup, StateFile);
                ErrorLog.Write("Settings", backup != null
                    ? "state.json could not be read. The copy from the save before is used, and the damaged file is kept as state.json.damaged."
                    : "state.json could not be read and there is no copy of it. It is kept as state.json.damaged.");
            }
            catch (Exception ex) { ErrorLog.Write("Setting the damaged settings aside failed", ex); }
            return backup ?? new AppState();
        }
    }

    public static void SaveState(AppState state) { lock (StateLock) Save(StateFile, state, StateBackup); }
    public static List<Track> LoadLibrary() => Load<List<Track>>(LibraryFile) ?? [];
    public static void SaveLibrary(List<Track> tracks) => Save(LibraryFile, tracks);

    static readonly string LayoutFile = IOPath.Combine(Dir, "layout.json");

    public static Sonora.Appearance.Layout.DockLayout? LoadLayout()
    {
        try { return File.Exists(LayoutFile) ? Sonora.Appearance.Layout.DockLayout.Parse(File.ReadAllText(LayoutFile)) : null; }
        catch { return null; }
    }

    public static void SaveLayout(Sonora.Appearance.Layout.DockLayout layout)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var tmp = LayoutFile + ".tmp";
            File.WriteAllText(tmp, layout.ToJson());
            File.Move(tmp, LayoutFile, overwrite: true);
        }
        catch { /* best effort */ }
    }

    static T? Load<T>(string path)
    {
        try
        {
            if (!File.Exists(path)) return default;
            using var s = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(s, Options);
        }
        catch
        {
            return default;
        }
    }

    static void Save<T>(string path, T value, string? backup = null)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var tmp = path + ".tmp";
            using (var s = File.Create(tmp))
                JsonSerializer.Serialize(s, value, Options);
            if (backup != null && File.Exists(path)) File.Replace(tmp, path, backup);
            else File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            // Persisting is best effort.
        }
    }
}
