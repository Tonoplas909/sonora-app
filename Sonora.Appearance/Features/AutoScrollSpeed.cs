namespace Sonora.Appearance.Features;

/// <summary>
/// How fast a page scrolls after a middle click, from how far the pointer is from where it was clicked: not at all close to
/// it, slowly enough to read a little further, then faster and faster.
/// </summary>
public static class AutoScrollSpeed
{
    /// <summary>Within this distance of the click nothing moves, so there is a place to rest.</summary>
    public const double DeadZone = 12;

    /// <summary>Pixels per second for a distance in pixels; negative is up, for both.</summary>
    public static double PixelsPerSecond(double distance)
    {
        var beyond = Math.Abs(distance) - DeadZone;
        return beyond <= 0 ? 0 : Math.Sign(distance) * (4 * beyond + 0.03 * beyond * beyond);
    }
}
