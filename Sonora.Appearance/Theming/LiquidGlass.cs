namespace Sonora.Appearance.Theming;

/// <summary>
/// The colours Verre liquide is made of: three halos drawn from the accent, and the glass laid over them. What is
/// drawn and what the accent must stay readable on both come from here, so they cannot drift apart.
/// </summary>
public static class LiquidGlass
{
    /// <summary>The coloured halos behind the panels, with their opacity (the other styles draw them fainter).</summary>
    public static Argb[] Halos(Argb accent, bool liquid = true)
    {
        var (h, s, _) = accent.ToHsl();
        var saturation = Math.Max(s, liquid ? 0.8 : 0.5);
        return
        [
            accent with { A = (byte)(liquid ? 0xD0 : 0xA0) },
            Argb.FromHsl(h + 70, saturation, 0.55, (byte)(liquid ? 0xC0 : 0x90)),
            Argb.FromHsl(h - 70, saturation, 0.5, (byte)(liquid ? 0xB0 : 0x80)),
        ];
    }

    /// <summary>The glass of a panel, from its top to its bottom: lighter at the top, as a dome catches the light.</summary>
    public static Argb[] Fill(Argb surface, bool light) =>
    [
        Whiter(surface, light ? 0.6 : 0.22, (byte)(light ? 0x99 : 0x80)),
        Whiter(surface, light ? 0.3 : 0.06, (byte)(light ? 0x66 : 0x52)),
        Whiter(surface, 0, (byte)(light ? 0x59 : 0x47)),
    ];

    /// <summary>Every colour a text on a glass panel can have behind it: the glass over the background, bare or under a halo.</summary>
    public static List<Argb> Behind(Argb surface, IEnumerable<Argb> background, Argb accent, bool light)
    {
        var fill = Fill(surface, light);
        var halos = Halos(accent);
        return
        [
            .. from ground in background
               from backdrop in halos.Select(halo => halo.Over(ground)).Prepend(ground)
               from glass in fill
               select glass.Over(backdrop),
        ];
    }

    static Argb Whiter(Argb c, double t, byte alpha) =>
        new(alpha, (byte)(c.R + (255 - c.R) * t), (byte)(c.G + (255 - c.G) * t), (byte)(c.B + (255 - c.B) * t));
}
