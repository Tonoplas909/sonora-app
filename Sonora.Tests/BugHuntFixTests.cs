using Sonora.Appearance.Features;
using Sonora.Appearance.Theming;

namespace Sonora.Tests;

/// <summary>Regressions for the bugs filed as issues #43 to #46.</summary>
public class BugHuntFixTests
{
    sealed record Song(string Title, string Artist, double Seconds);

    static LocalMatcher<Song> Matcher(params Song[] songs) => new(songs, s => new TrackKey(s.Title, s.Artist, s.Seconds));

    [Theory]
    [InlineData("A")]
    [InlineData("Rad")]
    [InlineData("head")]
    public void Matcher_ARawFragmentOfAnArtistNameIsNotTheArtist(string wanted)
    {
        var m = Matcher(new Song("Creep", "Radiohead", 238));
        Assert.Null(m.Find(new TrackKey("Creep", wanted, 238)));
    }

    [Theory]
    [InlineData("Radiohead", "Radiohead")]
    [InlineData("Radiohead feat. Someone", "Radiohead")]
    [InlineData("Radiohead", "Someone & Radiohead")]
    [InlineData("A, B", "B")]
    public void Matcher_ASharedWholeArtistNameStillMatches(string wanted, string onDisk)
    {
        var m = Matcher(new Song("Creep", onDisk, 238));
        Assert.NotNull(m.Find(new TrackKey("Creep", wanted, 238)));
    }

    [Theory]
    [InlineData("# FFFFF")]
    [InlineData("#FFFFF ")]
    [InlineData("#1234567 ")]
    [InlineData("# 12345678")]
    public void Argb_RejectsStraySpaces(string s) => Assert.False(Argb.TryParse(s, out _));

    [Theory]
    [InlineData("#0FFFFF")]
    [InlineData("#80ABCDEF")]
    public void Argb_StillReadsWellFormedColours(string s) => Assert.True(Argb.TryParse(s, out _));

    [Fact]
    public void Fold_SurvivesALoneSurrogate()
    {
        Assert.Equal("abc\ud800def", ListQuery.Fold("ABC\ud800DEF"));
        Assert.Equal("cafe", ListQuery.Fold("Café"));
    }

    [Fact]
    public void Themes_AHandMadeFileIsEditedAndDeletedInPlace()
    {
        var dir = TestThemes.TempDir();
        var file = Path.Combine(dir, "My Theme.json");
        File.WriteAllText(file, "{\"name\":\"Mine\",\"colors\":{\"accent\":\"#112233\"}}");

        var c = new ThemeCatalog(dir);
        c.Load();
        Assert.Equal("my-theme", c.Themes.Single(t => !t.BuiltIn).Id);

        c.Rename("my-theme", "Renamed");
        Assert.Equal(["My Theme.json"], Directory.GetFiles(dir).Select(Path.GetFileName));

        var again = new ThemeCatalog(dir);
        again.Load();
        Assert.Equal("Renamed", again.Themes.Single(t => !t.BuiltIn).Name);
        Assert.Empty(again.LoadErrors);

        again.Delete("my-theme");
        Assert.Empty(Directory.GetFiles(dir));
    }

    [Fact]
    public void Themes_ANewThemeNeverOverwritesAnotherThemesFile()
    {
        var dir = TestThemes.TempDir();
        File.WriteAllText(Path.Combine(dir, "foo.json"), "{\"id\":\"bar\",\"name\":\"Bar\",\"colors\":{}}");

        var c = new ThemeCatalog(dir);
        c.Load();
        var made = c.Get("liquide").Clone();
        made.Id = "foo";
        made.BuiltIn = false;
        c.Save(made);

        Assert.Equal(2, Directory.GetFiles(dir).Length);
        var again = new ThemeCatalog(dir);
        again.Load();
        Assert.Contains(again.Themes, t => t.Id == "bar" && t.Name == "Bar");
    }
}
