using Sonora.Appearance.Features;

namespace Sonora.Tests;

public class ListenBrainzApiTests
{
    [Fact]
    public void ParseToken_ValidTokenGivesTheUser()
    {
        var check = ListenBrainzApi.ParseToken("""{"code":200,"message":"Token valid.","valid":true,"user_name":"mr_monkey"}""");
        Assert.True(check.Valid);
        Assert.Equal("mr_monkey", check.UserName);
    }

    [Fact]
    public void ParseToken_TheEndpointAnswers200ForABadToken_SoOnlyValidCounts()
    {
        var check = ListenBrainzApi.ParseToken("""{"code":200,"message":"Token invalid.","valid":false}""");
        Assert.False(check.Valid);
        Assert.Equal("", check.UserName);
    }

    [Fact]
    public void ParseToken_ValidWithoutAUserNameIsUnusable()
    {
        Assert.False(ListenBrainzApi.ParseToken("""{"valid":true}""").Valid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<html>502 Bad Gateway</html>")]
    [InlineData("[1,2]")]
    public void EveryReader_TreatsNonsenseAsNothing(string? body)
    {
        Assert.False(ListenBrainzApi.ParseToken(body).Valid);
        Assert.Empty(ListenBrainzApi.ParseArtists(body));
        Assert.Empty(ListenBrainzApi.ParseRecordings(body));
        Assert.Empty(ListenBrainzApi.ParseActivity(body));
        Assert.Empty(ListenBrainzApi.ParseReleases(body));
        Assert.Empty(ListenBrainzApi.ParseYears(body));
        Assert.Empty(ListenBrainzApi.ParseGenres(body));
        Assert.Empty(ListenBrainzApi.ParseRecommendations(body));
        Assert.Empty(ListenBrainzApi.ParseRecordingMetadata(body));
        Assert.Equal(-1, ListenBrainzApi.ParseListenCount(body));
    }

    [Fact]
    public void ParseArtists_ReadsNamesAndCounts()
    {
        var rows = ListenBrainzApi.ParseArtists("""
            {"payload":{"artists":[{"artist_name":"Daft Punk","listen_count":42},{"artist_name":"Air","listen_count":7}]}}
            """);
        Assert.Equal(["Daft Punk", "Air"], rows.Select(r => r.Name));
        Assert.Equal([42, 7], rows.Select(r => r.Listens));
    }

    [Fact]
    public void ParseArtists_SkipsRowsWithoutAName_AndToleratesAMissingCount()
    {
        var rows = ListenBrainzApi.ParseArtists("""
            {"payload":{"artists":[{"listen_count":3},{"artist_name":"Air"},"oops",{"artist_name":"Moby","listen_count":"x"}]}}
            """);
        Assert.Equal(["Air", "Moby"], rows.Select(r => r.Name));
        Assert.All(rows, r => Assert.Equal(0, r.Listens));
    }

    [Fact]
    public void ParseRecordings_KeepsTheArtistOfEachTrack()
    {
        var rows = ListenBrainzApi.ParseRecordings("""
            {"payload":{"recordings":[{"track_name":"One More Time","artist_name":"Daft Punk","release_name":"Discovery","listen_count":12}]}}
            """);
        var row = Assert.Single(rows);
        Assert.Equal("One More Time", row.Name);
        Assert.Equal("Daft Punk", row.Artist);
        Assert.Equal(12, row.Listens);
    }

    [Fact]
    public void ParseActivity_ReadsTheStartOfEachSlice()
    {
        var rows = ListenBrainzApi.ParseActivity("""
            {"payload":{"listening_activity":[{"from_ts":1700000000,"to_ts":1700086399,"time_range":"Tuesday","listen_count":5},{"to_ts":1}]}}
            """);
        var row = Assert.Single(rows);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1700000000).UtcDateTime, row.FromUtc);
        Assert.Equal(5, row.Listens);
    }

    [Fact]
    public void ParseListenCount_ReadsThePayload()
    {
        Assert.Equal(12345, ListenBrainzApi.ParseListenCount("""{"payload":{"count":12345}}"""));
        Assert.Equal(-1, ListenBrainzApi.ParseListenCount("""{"payload":{}}"""));
    }

    [Fact]
    public void Ranges_AreTheOnesThePageOffers()
    {
        Assert.True(ListenBrainzApi.IsKnownRange("this_week"));
        Assert.True(ListenBrainzApi.IsKnownRange("all_time"));
        Assert.False(ListenBrainzApi.IsKnownRange("../../x"));
        Assert.False(ListenBrainzApi.IsKnownRange(null));
    }

    [Fact]
    public void ParseReleases_ReadsAlbumArtistAndCount()
    {
        var rows = ListenBrainzApi.ParseReleases("""
            {"payload":{"releases":[{"release_name":"Discovery","artist_name":"Daft Punk","listen_count":30,"release_mbid":""},{"release_name":"","listen_count":5}]}}
            """);
        var row = Assert.Single(rows); // a release with no name cannot be shown
        Assert.Equal(("Discovery", "Daft Punk", 30), (row.Name, row.Artist, row.Listens));
    }

    [Fact]
    public void ParseYears_ReadsYearsAndSkipsOnesWithoutANumber()
    {
        var years = ListenBrainzApi.ParseYears("""
            {"payload":{"era_activity":[{"year":1999,"listen_count":4},{"year":"x","listen_count":9},{"listen_count":2},{"year":2024,"listen_count":1}]}}
            """);
        Assert.Equal([new LbYear(1999, 4), new LbYear(2024, 1)], years);
    }

    [Fact]
    public void ParseGenres_AddsUpTheHoursOfEachGenreAndRanksThem()
    {
        // The shape the server really sends: wrapped in "payload", one entry per genre and hour.
        var genres = ListenBrainzApi.ParseGenres("""
            {"payload":{"genre_activity":[
              {"genre":"rock","hour":11,"listen_count":5},{"genre":"ambient","hour":9,"listen_count":9},
              {"genre":"Rock","hour":14,"listen_count":6},{"genre":"jazz","hour":1,"listen_count":0}]}}
            """);
        Assert.Equal(["rock", "ambient"], genres.Select(g => g.Name)); // jazz had no listens; rock is 11, ambient 9
        Assert.Equal([11, 9], genres.Select(g => g.Listens));
    }

    [Fact]
    public void ParseGenres_AlsoReadsTheTopLevelResultTheDocumentationDescribes()
    {
        var genres = ListenBrainzApi.ParseGenres("""{"result":[{"genre":"electronic","hour":10,"listen_count":13}]}""");
        Assert.Equal("electronic", Assert.Single(genres).Name);
    }

    [Fact]
    public void ParseRecommendations_ReturnsTheBestScoredFirstWithoutDuplicates()
    {
        var mbids = ListenBrainzApi.ParseRecommendations("""
            {"payload":{"mbids":[{"recording_mbid":"b","score":0.2},{"recording_mbid":"a","score":0.9},{"recording_mbid":"b","score":0.1},{"score":5}]}}
            """);
        Assert.Equal(["a", "b"], mbids);
    }

    [Fact]
    public void ParseRecordingMetadata_ReadsTitleArtistAndIsrc_AndSkipsWhatSpotifyCouldNotFind()
    {
        var recordings = ListenBrainzApi.ParseRecordingMetadata("""
            {"m1":{"artist":{"name":"Tycho"},"recording":{"name":"Awake","isrcs":["US2J71309901","X"]}},
             "m2":{"artist":{"name":"Air"},"recording":{"name":"Cherry Blossom Girl","isrcs":[]}},
             "m3":{"recording":{"name":"No artist"}},
             "m4":{"artist":{"name":"Nobody"},"recording":{}}}
            """);
        Assert.Equal([new LbRecording("m1", "Awake", "Tycho", "US2J71309901"), new LbRecording("m2", "Cherry Blossom Girl", "Air", "")], recordings);
    }
}
