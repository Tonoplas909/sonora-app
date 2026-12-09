using Sonora.Appearance.Features;
using Sonora.Models;
using Sonora.Spotify;

namespace Sonora.Services;

/// <summary>
/// Chooses the tracks of the discovery mix (issue #32), batch after batch, for as long as it plays. Two ways of
/// finding music the user does not know yet are used in turn, since each runs dry or misses on its own:
/// what ListenBrainz's model recommends to them (when a ListenBrainz account is set), and what other listeners play
/// alongside the artists they play most (similar artists, from MusicBrainz and ListenBrainz). Either way the tracks
/// are Spotify tracks, found by ISRC or by name, so they play like any other. A track is never offered twice,
/// and nothing the user has liked, or by an artist they follow or play most, is offered as a discovery.
/// </summary>
public sealed class DiscoveryMixService(DiscoveryService discovery, SpotifyAccount spotify)
{
    /// <summary>How many tracks a batch aims for: enough to play for half an hour or so before the next one is needed.</summary>
    public const int BatchSize = 10;

    readonly HashSet<string> _offered = [];
    readonly Queue<LbRecording> _recommended = new();
    DateTime _recommendationsFetchedUtc = DateTime.MinValue;
    int _turn;
    int _seedCursor;
    readonly List<string> _notes = [];

    /// <summary>What each source found, or why it found nothing, for the last batch: written to the error log when a mix comes up empty.</summary>
    public string Diagnosis => string.Join(Environment.NewLine, _notes);

    /// <summary>True when ListenBrainz or MusicBrainz could not be reached during the last batch, so an empty batch is not "nothing new" but a network problem.</summary>
    public bool ServiceUnreachable { get; private set; }

    /// <summary>Starts a new mix: what was offered before may be offered again.</summary>
    public void Reset()
    {
        _offered.Clear();
        _recommended.Clear();
        _recommendationsFetchedUtc = DateTime.MinValue;
        _turn = 0;
        _seedCursor = Random.Shared.Next(1 << 16);
    }

    /// <summary>
    /// The next batch, in a shuffled order. Empty when nothing could be found (no recommendations yet, nothing new
    /// among the similar artists, or Spotify refusing the searches): the caller carries on with what is queued.
    /// </summary>
    public async Task<List<Track>> NextBatchAsync(string? listenBrainzUser, CancellationToken ct)
    {
        _notes.Clear();
        ServiceUnreachable = false;
        var sources = new List<Func<Task<List<Track>>>>();
        if (string.IsNullOrWhiteSpace(listenBrainzUser)) _notes.Add("No ListenBrainz account is set: only similar artists are used.");
        else sources.Add(() => FromRecommendationsAsync(listenBrainzUser, ct));
        sources.Add(() => FromSimilarArtistsAsync(ct));

        var batch = new List<Track>();
        var first = _turn++ % sources.Count; // alternate which one gets the first try
        for (int i = 0; i < sources.Count && batch.Count < BatchSize / 2; i++)
        {
            try { batch.AddRange(await sources[(first + i) % sources.Count]()); }
            catch (SpotifyException ex) { _notes.Add($"Spotify refused a search: {ex.Message}"); } // the other source, or the next batch, may do better
        }
        var picked = batch.Take(BatchSize).ToArray();
        Random.Shared.Shuffle(picked);
        return [.. picked];
    }

    // ---------------- ListenBrainz's recommendations ----------------

    async Task<List<Track>> FromRecommendationsAsync(string user, CancellationToken ct)
    {
        // The recommendations change slowly: fetched again only when the last ones are used up, and not more than once an hour.
        if (_recommended.Count == 0 && DateTime.UtcNow - _recommendationsFetchedUtc > TimeSpan.FromHours(1))
        {
            _recommendationsFetchedUtc = DateTime.UtcNow;
            var fetched = await discovery.RecommendedRecordingsAsync(user, 100, ct);
            ServiceUnreachable |= discovery.Unreachable;
            _notes.Add($"ListenBrainz recommendations: {fetched.Count}{Because()}");
            foreach (var recording in fetched) _recommended.Enqueue(recording);
        }
        else if (_recommended.Count == 0) _notes.Add("ListenBrainz recommendations: all used up, the next ones are asked for after an hour");

        var found = new List<Track>();
        int tried = 0;
        while (found.Count < BatchSize && _recommended.TryDequeue(out var recording))
        {
            ct.ThrowIfCancellationRequested();
            tried++;
            if (await FindOnSpotifyAsync(recording, ct) is { } track && Offer(track)) found.Add(track);
        }
        if (tried > 0) _notes.Add($"Recommendations found on Spotify: {found.Count} of {tried} tried");
        return found;
    }

    /// <summary>The Spotify track of a recording: by ISRC, which is exact, otherwise by title and artist.</summary>
    async Task<Track?> FindOnSpotifyAsync(LbRecording recording, CancellationToken ct)
    {
        if (recording.Isrc.Length > 0 && (await spotify.SearchAsync($"isrc:{recording.Isrc}", ct)).Tracks.FirstOrDefault() is { } exact)
            return exact;
        var results = await spotify.SearchAsync($"track:\"{recording.Title}\" artist:\"{recording.Artist}\"", ct);
        return results.Tracks.FirstOrDefault(t => SearchRank.Score(recording.Title, t.Title) >= 700
                                                  && SearchRank.Score(recording.Artist, t.Artist) > 0);
    }

    // ---------------- similar artists ----------------

    async Task<List<Track>> FromSimilarArtistsAsync(CancellationToken ct)
    {
        var seeds = spotify.TopArtists.Count > 0 ? spotify.TopArtists : spotify.Artists;
        if (seeds.Count == 0) { _notes.Add("Similar artists: no top or followed artists are loaded from Spotify to start from"); return []; }
        var known = spotify.Artists.Concat(spotify.TopArtists).Select(a => a.Name).ToHashSet(StringComparer.CurrentCultureIgnoreCase);

        var found = new List<Track>();
        for (int attempt = 0; attempt < 3 && found.Count < BatchSize; attempt++)
        {
            var seed = seeds[_seedCursor++ % seeds.Count]; // each batch starts from another of the artists they play most
            var similars = await discovery.SimilarArtistsAsync(seed.Name, ct);
            ServiceUnreachable |= discovery.Unreachable;
            var unknown = similars.Where(s => !known.Contains(s.Name)).ToList();
            var before = found.Count;
            int searched = 0, matched = 0;
            foreach (var similar in unknown.Take(6))
            {
                ct.ThrowIfCancellationRequested();
                if (found.Count >= BatchSize) break;
                searched++;
                var results = await spotify.SearchAsync($"artist:\"{similar.Name}\"", ct);
                var artist = results.Artists.FirstOrDefault(a => SearchRank.Score(similar.Name, a.Name) >= 700);
                if (artist == null) continue;
                matched++;
                var tracks = results.Tracks.Where(t => t.ArtistUri == artist.Uri || t.Artist.Contains(artist.Name, StringComparison.CurrentCultureIgnoreCase));
                found.AddRange(tracks.Where(Offer).Take(2)); // a couple of tracks each, so one artist does not fill the batch
            }
            _notes.Add($"Similar artists of \"{seed.Name}\": {similars.Count} listed{Because()}, {unknown.Count} not already known, {searched} searched on Spotify, {matched} matched an artist, {found.Count - before} new tracks");
        }
        return found;
    }

    /// <summary>The reason the last ListenBrainz or MusicBrainz lookup gave nothing, as " (reason)", or nothing at all.</summary>
    string Because() => discovery.LastProblem is { } problem ? $" ({problem})" : "";

    /// <summary>True, and remembered, for a track that has not been offered and is not one the user already knows.</summary>
    bool Offer(Track track) => track.Uri != null && !track.IsLiked && _offered.Add(track.Uri);
}
