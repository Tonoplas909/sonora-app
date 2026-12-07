namespace Sonora.Appearance.Features;

/// <summary>
/// The two kinds of release Sonora can update to. <b>Stable</b> is every ordinary release. <b>Beta</b> adds the
/// versions still being tested: a tag with a pre-release part (<c>v1.5.0-beta.1</c>) is a beta, packed on Velopack's
/// <c>beta</c> channel and published as a GitHub pre-release. Someone on the beta channel is also offered every stable
/// release, so leaving a beta behind only needs the next stable version.
/// </summary>
public static class UpdateChannels
{
    public const string Stable = "stable";
    public const string Beta = "beta";

    /// <summary>The name of the beta channel in Velopack (<c>vpk pack --channel beta</c>). Stable uses Velopack's default channel.</summary>
    public const string BetaPackageChannel = "beta";

    /// <summary>
    /// Velopack's default channel on Windows, the one stable releases are packed on (<c>releases.win.json</c>). It is named
    /// explicitly when looking for stable releases: a copy installed from the beta channel would otherwise keep looking in
    /// its own channel and never see them.
    /// </summary>
    public const string StablePackageChannel = "win";

    public static readonly string[] All = [Stable, Beta];

    /// <summary>Anything that is not "beta" is stable, so a damaged or future settings file can never leave the user on an unknown channel.</summary>
    public static string Normalize(string? channel) =>
        string.Equals(channel?.Trim(), Beta, StringComparison.OrdinalIgnoreCase) ? Beta : Stable;

    /// <summary>The channel a version belongs to: a pre-release version ("1.5.0-beta.1") is a beta, build metadata ("+abc") is ignored.</summary>
    public static string ChannelOf(string? version)
    {
        var core = (version ?? "").Split('+')[0];
        return core.Contains('-') ? Beta : Stable;
    }
}
