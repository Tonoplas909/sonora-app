namespace Sonora.Appearance.Features;

/// <summary>When each local file was liked, so that liked files and liked Spotify songs can be listed together by date.</summary>
public static class LikedDates
{
    /// <summary>
    /// Gives a date to the files liked before Sonora kept one. A file cannot have been liked before it existed here, nor
    /// before a file liked earlier: the later of the two is the best estimate, and it keeps the order they were liked in.
    /// </summary>
    /// <param name="newestFirst">The liked files, the last one liked first.</param>
    /// <param name="dates">Known dates (UTC ticks) by file; the missing ones are added.</param>
    /// <param name="created">When a file appeared on this machine (UTC ticks), 0 when unknown.</param>
    public static void Backfill(IReadOnlyList<string> newestFirst, IDictionary<string, long> dates, Func<string, long> created)
    {
        long earliest = 0;
        for (int i = newestFirst.Count - 1; i >= 0; i--)
        {
            var file = newestFirst[i];
            if (!dates.TryGetValue(file, out var date)) dates[file] = date = Math.Max(earliest, created(file));
            earliest = Math.Max(earliest, date);
        }
    }
}
