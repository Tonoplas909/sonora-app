using System.Text.Json.Serialization;
using Sonora.Core;
using Sonora.Appearance.Localization;

namespace Sonora.Models;

public sealed class Track : ObservableObject
{
    public string Path { get; set; } = "";
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public string Album { get; set; } = "";
    public string AlbumArtist { get; set; } = "";
    public string Genre { get; set; } = "";
    public uint TrackNumber { get; set; }
    public uint Year { get; set; }
    public double DurationSec { get; set; }
    public long FileTicks { get; set; }
    public long FileSize { get; set; }

    /// <summary>spotify:track:… (or spotify:episode:…) for Spotify items; null for local files.</summary>
    [JsonIgnore] public string? Uri { get; set; }
    [JsonIgnore] public string? ArtistUri { get; set; }
    [JsonIgnore] public bool IsSpotify => Uri != null;

    /// <summary>
    /// spotify:local:… for a local file listed in a Spotify playlist (added in Spotify's own app: the API cannot add one).
    /// Spotify knows only its name, not where the file is, so Sonora looks for it on this machine.
    /// </summary>
    [JsonIgnore] public string? LocalRef { get; set; }
    /// <summary>A <see cref="LocalRef"/> entry whose file is not (yet) found here: listed, greyed, skipped when playing, until it is located.</summary>
    [JsonIgnore] public bool IsMissing { get; set; }

    /// <summary>
    /// A local file of the user's Spotify library that another device is playing right now: Sonora shows what it is,
    /// but it is not a file of this machine, so it is kept out of the "last played" and recent-albums memory.
    /// </summary>
    [JsonIgnore] public bool IsRemoteLocal { get; set; }
    [JsonIgnore] public string? SpotifyId => Uri?[(Uri.LastIndexOf(':') + 1)..];

    Album? _albumRef;
    [JsonIgnore]
    public Album? AlbumRef
    {
        get => _albumRef;
        set
        {
            if (ReferenceEquals(_albumRef, value)) return;
            if (_albumRef != null) _albumRef.PropertyChanged -= OnAlbumChanged;
            _albumRef = value;
            if (value != null) value.PropertyChanged += OnAlbumChanged;
            OnPropertyChanged(nameof(ArtPath));
        }
    }

    string? _customArt;
    /// <summary>A cover the user chose for this one local file (see <see cref="AppState.TrackCovers"/>); null for the album's.</summary>
    [JsonIgnore] public string? CustomArt { get => _customArt; set { if (Set(ref _customArt, value)) OnPropertyChanged(nameof(ArtPath)); } }

    /// <summary>The cover shown wherever this track appears: its own if the user chose one, otherwise its album's.</summary>
    [JsonIgnore] public string? ArtPath => _customArt ?? _albumRef?.ArtPath;

    void OnAlbumChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Models.Album.ArtPath) && _customArt == null) OnPropertyChanged(nameof(ArtPath));
    }

    [JsonIgnore] public string PrimaryArtist => string.IsNullOrWhiteSpace(AlbumArtist) ? Artist : AlbumArtist;
    [JsonIgnore] public string AlbumKey => (PrimaryArtist + "\u001f" + Album).ToLowerInvariant();
    [JsonIgnore] public string DurationText => Fmt.Time(DurationSec);

    string? _searchKey;
    [JsonIgnore] public string SearchKey => _searchKey ??= Fmt.Fold($"{Title} {Artist} {Album} {AlbumArtist}");

    bool _isCurrent;
    [JsonIgnore] public bool IsCurrent { get => _isCurrent; set => Set(ref _isCurrent, value); }

    bool _isLiked;
    [JsonIgnore] public bool IsLiked { get => _isLiked; set => Set(ref _isLiked, value); }
}

/// <summary>A numbered row in a track list (allows duplicates inside playlists). <paramref name="Source"/> is the track's position in the underlying list when that differs from the displayed <paramref name="Number"/> (a filtered or sorted playlist), -1 when unknown.</summary>
public sealed record TrackRow(int Number, Track Track, int Source = -1);

/// <summary>
/// The entries of a track list, with when each one was added (ticks, in the same order as the tracks) when the
/// source knows. Without dates, the order of the list is taken as the order of addition.
/// <paramref name="Positions"/> says where each track sits in the playlist itself, when some of its entries are not
/// among the tracks (files that are gone): that position is the one to remove or move.
/// </summary>
public sealed record PlaylistContent(List<Track> Tracks, List<long>? Added = null, List<int>? Positions = null);

public sealed class Album : ObservableObject
{
    public required string Key { get; init; }
    public required string Title { get; init; }
    public required string Artist { get; init; }
    public uint Year { get; set; }
    public List<Track> Tracks { get; } = [];
    public string? Uri { get; init; }
    public string? SpotifyId => Uri?[(Uri.LastIndexOf(':') + 1)..];
    /// <summary>ISO release date (Spotify), used to sort new releases.</summary>
    public string ReleaseDate { get; set; } = "";
    /// <summary>True for a podcast show (shown and played like an album of episodes).</summary>
    public bool IsShow => Uri?.StartsWith("spotify:show:", StringComparison.Ordinal) == true;

    string? _artPath;
    public string? ArtPath { get => _artPath; set => Set(ref _artPath, value); }

    public string Subtitle => Year > 0 ? $"{Year} • {Artist}" : Artist;
}

public sealed class Artist : ObservableObject
{
    public required string Name { get; init; }
    public string? Uri { get; init; }
    public string? SpotifyId => Uri?[(Uri.LastIndexOf(':') + 1)..];
    public List<Album> Albums { get; } = [];
    public List<Track> Tracks { get; } = [];

    string? _artPath;
    public string? ArtPath { get => _artPath; set => Set(ref _artPath, value); }

    public string Subtitle => Loc.T("kind.artist");
}

public sealed class Genre
{
    public required string Name { get; init; }
    public List<Track> Tracks { get; } = [];
}

public sealed class Playlist : ObservableObject
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>What tells this playlist from another of the same name: what the player remembers as playing from it, and its pin.</summary>
    [JsonIgnore] public string Key => "playlist:" + Id;

    string _name = "";
    public string Name { get => _name; set => Set(ref _name, value); }

    public List<string> Paths { get; set; } = [];

    string? _artPath;
    [JsonIgnore] public string? ArtPath { get => _artPath; set => Set(ref _artPath, value); }

    /// <summary>How many entries point to a file the library does not have: kept, but neither shown nor counted.</summary>
    [JsonIgnore] public int Missing { get; set; }

    [JsonIgnore] public string Subtitle => Loc.T("library.subtitle_playlist", Loc.Count("count.tracks", Paths.Count - Missing));

    public void Touch() => OnPropertyChanged(nameof(Subtitle));
}

/// <summary>A playlist that lives in the user's Spotify account.</summary>
public sealed class SpotifyPlaylist : ObservableObject
{
    public required string Id { get; init; }
    public required string Uri { get; init; }

    string _name = "";
    public required string Name { get => _name; set => Set(ref _name, value); }
    public string Owner { get; init; } = "";
    public string OwnerId { get; init; } = "";
    public int TrackCount { get; init; }

    bool _isPublic;
    /// <summary>Whether the playlist is listed on the owner's profile.</summary>
    public bool IsPublic { get => _isPublic; set => Set(ref _isPublic, value); }

    bool _isCollaborative;
    /// <summary>Whether other people can add to it (Spotify only allows this on a private playlist).</summary>
    public bool IsCollaborative { get => _isCollaborative; set => Set(ref _isCollaborative, value); }

    string? _artPath;
    public string? ArtPath { get => _artPath; set => Set(ref _artPath, value); }

    public string Subtitle => string.IsNullOrEmpty(Owner) ? Loc.T("kind.playlist") : Loc.T("library.subtitle_playlist", Owner);
}

public sealed record SpotifyDevice(string Id, string Name, string Type, bool IsActive);

public enum RepeatMode { Off, All, One }

/// <summary>What was playing when Sonora closed, enough to show it again and carry on from the same second.</summary>
public sealed class ResumePoint
{
    /// <summary>Local file path; empty for a Spotify item.</summary>
    public string Path { get; set; } = "";
    /// <summary>spotify:track:… or spotify:episode:…; empty for a local file.</summary>
    public string Uri { get; set; } = "";
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public string Album { get; set; } = "";
    public string? ArtUrl { get; set; }
    public double DurationSec { get; set; }
    public double PositionSec { get; set; }
    /// <summary>Where it was played from: a Spotify context URI, and the name shown for it (also how a local list is found again).</summary>
    public string? ContextUri { get; set; }
    public string ContextName { get; set; } = "";
}

public sealed class AppState
{
    public List<string> Folders { get; set; } = [];
    public List<string> Liked { get; set; } = [];
    /// <summary>When each file of <see cref="Liked"/> was liked (UTC ticks), to place it among the liked Spotify songs.</summary>
    public Dictionary<string, long> LikedAt { get; set; } = [];
    public List<Playlist> Playlists { get; set; } = [];
    public List<string> RecentAlbums { get; set; } = [];
    /// <summary>Files the user pointed to for local-file entries of Spotify playlists: spotify:local:… → path.</summary>
    public Dictionary<string, string> LocalLinks { get; set; } = [];
    /// <summary>Covers the user chose for single local files: file path → image in Sonora's covers folder.</summary>
    public Dictionary<string, string> TrackCovers { get; set; } = [];
    /// <summary>Lyrics the user picked by hand on LRCLIB for local files: file path → LRCLIB entry id.</summary>
    public Dictionary<string, long> LyricsLinks { get; set; } = [];
    public double Volume { get; set; } = 70;
    public bool Shuffle { get; set; }
    public RepeatMode Repeat { get; set; }
    public string? LastTrack { get; set; }
    /// <summary>The track, position and context to pick up again at the next launch. Null until something has played.</summary>
    public ResumePoint? Resume { get; set; }
    /// <summary>Where each podcast episode was left, in seconds, so it can be resumed.</summary>
    public Dictionary<string, double> EpisodePositions { get; set; } = [];
    public string SpotifyClientId { get; set; } = "";
    /// <summary>The user chose to use Sonora without a Spotify account: the sign-in screen stays away until they sign in or out again.</summary>
    public bool LocalOnly { get; set; }
    /// <summary>ListenBrainz user token. Empty means nothing is ever sent there.</summary>
    public string ListenBrainzToken { get; set; } = "";
    /// <summary>Order last chosen on a playlist screen (a key of <c>ListQuery.SortKeys</c>), applied to every playlist opened next.</summary>
    public string PlaylistSort { get; set; } = "default";
    public bool PlaylistSortDescending { get; set; }
    /// <summary>The interface language: a code such as "fr", or "auto" for the language of Windows.</summary>
    public string Language { get; set; } = Sonora.Appearance.Localization.LanguageCatalog.Auto;

    public string ThemeId { get; set; } = "liquide";
    /// <summary>Verre liquide only: the blurred cover of the current track as the window's background.</summary>
    /// <summary>The window icon takes the colour and shape of the theme (on by default).</summary>
    public bool ThemedIcon { get; set; } = true;
    public bool CoverBackground { get; set; }
    public double CoverBackgroundStrength { get; set; } = 0.55;
    /// <summary>Blur radius of that cover, 0 (sharp) to 120.</summary>
    public double CoverBackgroundBlur { get; set; } = 30;
    /// <summary>Picture shown behind the panels of themes with a one-colour background. Empty: none.</summary>
    public string BackgroundImage { get; set; } = "";
    /// <summary>How much of that picture shows through (the rest is the theme's colour).</summary>
    public double BackgroundImageStrength { get; set; } = 0.85;
    /// <summary>Last sub-theme (colour variant) chosen for each theme (style).</summary>
    public Dictionary<string, string> PaletteByStyle { get; set; } = [];
    /// <summary>Optional features (lyrics, podcasts, tops…) and their options.</summary>
    public Sonora.Appearance.Features.FeatureSettings Features { get; set; } = new();
    public Sonora.Appearance.Content.ContentSettings Content { get; set; } = Sonora.Appearance.Content.ContentSettings.Default();
}
