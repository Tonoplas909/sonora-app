namespace Sonora.Appearance.Features;

/// <summary>
/// How loud the volume slider feels against how much signal is really played. Hearing is roughly logarithmic: a
/// slider that scales the signal evenly makes the top half of its travel sound like nothing happens and cramps all
/// the useful quiet levels into its first few percent. Spotify, like most players, moves the slider along the
/// perceived loudness instead; the cube of the slider position is the usual stand-in (it falls about 10 dB for
/// each third of the travel, and, unlike a true logarithm, reaches silence at zero).
/// </summary>
public static class VolumeCurve
{
    /// <summary>The signal scale (0 to 1) that a slider position (0 to 100) stands for.</summary>
    public static double Gain(double slider)
    {
        var position = Math.Clamp(slider, 0, 100) / 100.0;
        return position * position * position;
    }
}
