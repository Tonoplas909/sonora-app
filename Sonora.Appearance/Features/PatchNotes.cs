using System.Text.RegularExpressions;

namespace Sonora.Appearance.Features;

public enum PatchNoteKind { Text, Heading, Item }

/// <summary>One line of the notes. <see cref="Text"/> may hold **bold**, *italic* and `code`; links are reduced to their text.</summary>
public sealed record PatchNote(PatchNoteKind Kind, string Text);

/// <summary>What one version changed. <see cref="Date"/> is empty for a version not released yet.</summary>
public sealed record PatchNotesVersion(string Version, string Date, IReadOnlyList<PatchNote> Notes);

/// <summary>
/// Reads CHANGELOG.md, the patch notes shown in the app. Its copy inside Sonora describes the version running; the one
/// at the tag of another version (<see cref="Url"/>) describes that version.
/// </summary>
public static partial class PatchNotes
{
    /// <summary>The patch notes this build was made with.</summary>
    public static string Bundled()
    {
        using var reader = new StreamReader(typeof(PatchNotes).Assembly.GetManifestResourceStream("CHANGELOG.md")!);
        return reader.ReadToEnd();
    }

    /// <summary>Where the patch notes of a released version are, as they were when it was released.</summary>
    public static string Url(string version) => $"https://raw.githubusercontent.com/Tonoplas909/sonora-app/v{version}/CHANGELOG.md";

    /// <summary>
    /// Every version of the file, newest first. "Next version", the section without a number, holds what the build of
    /// <paramref name="version"/> brings (a beta, usually): it takes that number, unless the file already has it.
    /// </summary>
    public static IReadOnlyList<PatchNotesVersion> Parse(string markdown, string version)
    {
        var versions = new List<PatchNotesVersion>();
        List<PatchNote>? notes = null; // null until the first version: what comes before is about the file itself
        foreach (var raw in markdown.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("## "))
            {
                var title = VersionTitle().Match(line);
                notes = [];
                versions.Add(title.Success
                    ? new PatchNotesVersion(title.Groups[1].Value, title.Groups[2].Value, notes)
                    : new PatchNotesVersion(line[3..], "", notes));
                continue;
            }
            if (notes == null || line.Length == 0 || LinkTarget().IsMatch(line)) continue;

            var text = Link().Replace(IssueReference().Replace(line, ""), "$1");
            if (text.StartsWith("- ")) notes.Add(new PatchNote(PatchNoteKind.Item, text[2..]));
            else if (Heading().Match(text) is { Success: true } heading) notes.Add(new PatchNote(PatchNoteKind.Heading, heading.Groups[1].Value));
            else notes.Add(new PatchNote(PatchNoteKind.Text, text));
        }

        versions.RemoveAll(v => v.Notes.Count == 0);
        if (versions.Count > 0 && Core(versions[0].Version) == null && versions.All(v => v.Version != version))
            versions[0] = versions[0] with { Version = version };
        return versions;
    }

    /// <summary>
    /// What going from one version to another brings: every version in between, for someone who skipped some. Going back
    /// to an older version shows the notes from that one on.
    /// </summary>
    public static IReadOnlyList<PatchNotesVersion> Between(string markdown, string from, string to)
    {
        var all = Parse(markdown, to);
        var newer = all.TakeWhile(v => IsNewer(v.Version, from)).ToList();
        if (newer.Count > 0) return newer;
        var target = all.SkipWhile(v => v.Version != to).ToList();
        return target.Count > 0 ? target : all;
    }

    /// <summary>The numbers decide; with the same ones, a pre-release comes before anything else.</summary>
    static bool IsNewer(string version, string than)
    {
        if (Core(version) is not { } a || Core(than) is not { } b) return false;
        return a > b || (a == b && version != than && UpdateChannels.ChannelOf(than) == UpdateChannels.Beta);
    }

    static Version? Core(string version) => Version.TryParse(version.Split('-', '+')[0], out var v) ? v : null;

    [GeneratedRegex(@"^## \[?(\d+\.\d+\.\d+[^\]\s]*)\]?(?: - (\S+))?$")]
    private static partial Regex VersionTitle();

    [GeneratedRegex(@"^\[[^\]]+\]: ")]
    private static partial Regex LinkTarget();

    /// <summary>" ([#12](…))", which only helps on GitHub.</summary>
    [GeneratedRegex(@" \(\[#\d+\]\([^)]*\)(?:, \[#\d+\]\([^)]*\))*\)")]
    private static partial Regex IssueReference();

    [GeneratedRegex(@"\[([^\]]+)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"^\*\*([^*]+)\*\*$")]
    private static partial Regex Heading();
}
