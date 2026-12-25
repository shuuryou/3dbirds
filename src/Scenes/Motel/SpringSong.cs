namespace Birds3D.Scenes.Motel;

/// <summary>
/// "Alle Vögel sind schon da", all the birds are here already. In Japan the same melody has been sung since 1883 as
/// "Kasumi ka kumo ka", about birdsong and cherry blossom. This is the first line, in F major, because there it fits
/// between the lowest and the highest wire. The composer is unknown.
/// </summary>
static class SpringSong
{
    /// <summary>
    /// Step counts up the stave from the gap above the lowest line: 0 is F, 1 is G on the line above it, 2 is A in the
    /// next gap. Beats are crotchets.
    /// </summary>
    public static readonly (int Step, float Beats)[] FirstLine =
    [
        (0, 1.5f), (2, 0.5f), (4, 1), (7, 1),
        (5, 1), (7, 0.5f), (5, 0.5f), (4, 2),
        (3, 1.5f), (4, 0.5f), (2, 1), (0, 1),
        (1, 2), (0, 2),
    ];
}
