using Sonora.Appearance.Features;

namespace Sonora.Tests;

public class PatchNotesTests
{
    const string Sample = """
        # Patch notes

        About the file.

        ## Next version

        **Fixed: playback**
        - No more skips ([#54](https://example.com/54)).
        - `Ctrl+M` and *Miami*, see [the site](https://example.com).

        ## [1.4.1] - 2026-12-09

        **Added**
        - **Play here:** bring the music here.

        ## [1.4.0] - 2026-12-07

        The first one.

        [1.4.1]: https://example.com/1.4.1
        """;

    static string[] Versions(IEnumerable<PatchNotesVersion> notes) => notes.Select(v => v.Version).ToArray();

    [Fact]
    public void Parse_ReadsVersionsAndLines()
    {
        var notes = PatchNotes.Parse(Sample, "1.4.2-beta.3");
        Assert.Equal(["1.4.2-beta.3", "1.4.1", "1.4.0"], Versions(notes));
        Assert.Equal(["", "2026-12-09", "2026-12-07"], notes.Select(v => v.Date));
        Assert.Equal([
            new(PatchNoteKind.Heading, "Fixed: playback"),
            new(PatchNoteKind.Item, "No more skips."),
            new(PatchNoteKind.Item, "`Ctrl+M` and *Miami*, see the site."),
        ], notes[0].Notes);
        Assert.Equal([new PatchNote(PatchNoteKind.Heading, "Added"), new(PatchNoteKind.Item, "**Play here:** bring the music here.")], notes[1].Notes);
        Assert.Equal([new PatchNote(PatchNoteKind.Text, "The first one.")], notes[2].Notes);
    }

    [Fact]
    public void Parse_WindowsLineEndings() =>
        Assert.Equal(["1.4.2", "1.4.1", "1.4.0"], Versions(PatchNotes.Parse(Sample.ReplaceLineEndings("\r\n"), "1.4.2")));

    [Fact] // a build from source is numbered like an old release
    public void Parse_KeepsNextVersion_WhenTheNumberIsAlreadyListed() =>
        Assert.Equal(["Next version", "1.4.1", "1.4.0"], Versions(PatchNotes.Parse(Sample, "1.4.0")));

    [Fact]
    public void Parse_LeavesOutAnEmptyVersion() =>
        Assert.Equal(["1.4.1"], Versions(PatchNotes.Parse("## Next version\n\n## [1.4.1] - 2026-12-09\n- A.\n", "1.4.1")));

    [Theory]
    [InlineData("1.4.1", "1.4.2", "1.4.2")]
    [InlineData("1.4.0", "1.4.2", "1.4.2,1.4.1")]                 // a version was skipped
    [InlineData("1.4.2-beta.3", "1.4.2-beta.4", "1.4.2-beta.4")]
    [InlineData("1.4.2-beta.3", "1.4.2", "1.4.2")]
    [InlineData("1.4.2-beta.3", "1.4.1", "1.4.1,1.4.0")]          // back to stable
    [InlineData("?", "1.4.2", "1.4.2,1.4.1,1.4.0")]
    public void Between_ShowsWhatTheUpdateBrings(string from, string to, string expected) =>
        Assert.Equal(expected.Split(','), Versions(PatchNotes.Between(Sample, from, to)));

    [Fact]
    public void Bundled_IsTheRealFile_BackToTheFirstVersion()
    {
        var notes = PatchNotes.Parse(PatchNotes.Bundled(), "99.0.0");
        Assert.Contains("1.4.1", Versions(notes));
        Assert.Equal("1.0.0", notes[^1].Version);
        Assert.All(notes, v => Assert.True(Version.TryParse(v.Version, out _), v.Version));
        Assert.All(notes.SelectMany(v => v.Notes), n => Assert.DoesNotContain("](", n.Text)); // no link left as raw text
    }
}
