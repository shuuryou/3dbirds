using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Scenery;

/// <summary>
/// A striped Venetian mooring pole. The stripes are not painted on the pole: they are the pole. Four long ribbons, each
/// in one color, lie side by side around a circle, and then the whole bundle is twisted like a stick of rock. That way
/// the border between two colors is the edge of a triangle, and stays sharp from any distance.
/// </summary>
public static class MooringPole
{
    const int Ribbons = 4;
    const int RibbonColumns = 2;            // cells across one ribbon; eight around the pole
    const int Rows = 16;
    const float Radius = 0.125f;            // meters
    const float TwistPerMeter = 1.9f;       // radians
    const float UnderWater = 1.2f;          // meters of it that nobody sees

    static readonly Vector3 Gold = Paint.Hex(0xD9A63A);

    /// <param name="foot">On the surface of the water.</param>
    /// <param name="height">Above that, in meters.</param>
    /// <param name="lean">How far the top is off, in meters. Hardly any of them stands up straight.</param>
    public static void Add(Stage stage, Vector3 foot, float height, Vector3 color, Vector3 stripe, Vector2 lean,
        List<Perch>? perches)
    {
        var mesh = stage.Solid;
        var axis = new Vector3(lean.X, height, lean.Y);
        var bottom = foot - axis * (UnderWater / height);
        var top = foot + axis;
        float length = height + UnderWater;
        for (int ribbon = 0; ribbon < Ribbons; ribbon++)
        {
            float start = ribbon * MathF.Tau / Ribbons;
            var paint = ribbon % 2 == 0 ? color : stripe;
            mesh.AddSurface(RibbonColumns, Rows,
                (u, v) =>
                {
                    float angle = start - u * MathF.Tau / Ribbons + v * length * TwistPerMeter;
                    return Vector3.Lerp(top, bottom, v) + OnCircle(angle, Radius);
                },
                (_, _, _) => paint);
        }
        // A golden cap, flat on top because so many have sat on it.
        mesh.Tube(top, top + new Vector3(0, 0.07f, 0), 0.165f, 0.165f, 10, Gold);
        mesh.Tube(top + new Vector3(0, 0.07f, 0), top + new Vector3(0, 0.17f, 0), 0.10f, 0.13f, 10, Gold);
        perches?.Add(new Perch(top + new Vector3(0, 0.17f, 0), Vector3.UnitY) { IsPrized = true });
    }
}
