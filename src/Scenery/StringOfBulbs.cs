using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A cable with light bulbs, from one house to the next. The bulbs only glow. Not one of them is a <see cref="Lamp"/>,
/// of which there can only be eight, and nobody has ever counted.
/// </summary>
public sealed class StringOfBulbs(Vector3 from, Vector3 to, float sag)
{
    const float BulbGap = 0.72f;            // meters
    const int Pieces = 18;
    const float Thickness = 0.018f;

    static readonly Vector3 Cable = Hex(0x1C1A20);
    static readonly Vector3 WarmWhite = Hex(0xFFC56E);

    public float Length { get; } = Vector3.Distance(from, to);

    /// <summary>A place on the cable, from 0 to 1. 4t(1 - t) is 0 at both ends and 1 in the middle.</summary>
    public Vector3 PointAt(float along) =>
        Vector3.Lerp(from, to, along) - new Vector3(0, sag * 4 * along * (1 - along), 0);

    /// <param name="perches">Receives places along the cable, between the bulbs.</param>
    /// <param name="first">Where the perches begin, from 0 to 1, and <paramref name="last"/> where they end.</param>
    public void Add(Stage stage, List<Perch>? perches = null, float first = 0.06f, float last = 0.94f)
    {
        var mesh = stage.Solid;
        for (int i = 0; i < Pieces; i++)
        {
            mesh.Tube(PointAt(i / (float)Pieces), PointAt((i + 1f) / Pieces), Thickness, Thickness, 3, Cable,
                caps: false);
        }
        int bulbs = (int)(Length / BulbGap);
        for (int i = 0; i <= bulbs; i++)
        {
            var socket = PointAt((i + 0.5f) / (bulbs + 1));
            mesh.Tube(socket, socket - new Vector3(0, 0.09f, 0), 0.028f, 0.032f, 4, Cable, caps: false);
            mesh.Glow = 2.2f;
            mesh.Ball(socket - new Vector3(0, 0.16f, 0), new(0.068f, 0.085f, 0.068f), detail: 1, WarmWhite);
            mesh.Glow = 0;
        }
        if (perches == null) return;
        for (float meters = first * Length; meters < last * Length; meters += BulbGap)
            perches.Add(new Perch(PointAt(meters / Length) + new Vector3(0, Thickness, 0), Vector3.UnitY));
    }
}
