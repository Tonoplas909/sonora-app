using System.Diagnostics;
using System.Text;
using System.Windows;

namespace Sonora.Services;

/// <summary>
/// Sonora's error log: a plain text file, <c>logs\errors.txt</c> in the data folder, that the Settings page opens. A WPF app
/// has no console, so without it a failure that only shows as a short notice (or kills the window while it is opening)
/// leaves nothing to look at or to send along with a bug report. Only errors and the reasons behind a feature coming
/// up empty are written, never anything about what is played. The file starts over at about a megabyte, keeping the
/// previous one as <c>errors.old.txt</c>.
/// </summary>
public static class ErrorLog
{
    const long MaxBytes = 1024 * 1024;
    static readonly object Gate = new();

    public static string Folder => System.IO.Path.Combine(StateStore.Dir, "logs");
    public static string Path => System.IO.Path.Combine(Folder, "errors.txt");

    public static void Write(string where, Exception ex) => Append(where, ex.ToString());

    public static void Write(string where, string message) => Append(where, message);

    static void Append(string where, string text)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);
                var file = new FileInfo(Path);
                if (file.Exists && file.Length > MaxBytes) file.MoveTo(System.IO.Path.Combine(Folder, "errors.old.txt"), overwrite: true);
                File.AppendAllText(Path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {where}\r\n{text}\r\n\r\n", Encoding.UTF8);
            }
        }
        catch
        {
            // Nothing sensible is left to do when even the log cannot be written.
        }
    }

    /// <summary>Shows the log in Explorer (the folder, when nothing has been logged yet).</summary>
    public static void Reveal()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var args = File.Exists(Path) ? $"/select,\"{Path}\"" : $"\"{Folder}\"";
            Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true });
        }
        catch
        {
            // Explorer could not be started: there is nowhere else to show it.
        }
    }

    /// <summary>Logs the error and tells the user where to find it, for a failure that ends the app.</summary>
    public static void Fatal(string where, Exception ex)
    {
        Write(where, ex);
        try { MessageBox.Show($"{ex.GetType().Name}: {ex.Message}\n\n{Path}", "Sonora", MessageBoxButton.OK, MessageBoxImage.Error); }
        catch { /* the message is also in the log */ }
    }
}
