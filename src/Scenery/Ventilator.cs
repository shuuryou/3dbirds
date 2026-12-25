using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// An onion of tin blades on a pipe, that turns in the slightest wind and draws the bad air out of the house. No
/// motor, no switch, and it never stops.
/// </summary>
public static class Ventilator
{
    const int Blades = 14;

    static readonly Vector3 Tin = Hex(0x8C9499);

    /// <param name="turnsPerSecond">Half a turn is a breeze.</param>
    public static void Add(Stage stage, Vector3 foot, float height, float radius, float turnsPerSecond)
    {
        var neck = foot + new Vector3(0, height, 0);
        stage.Solid.Tube(foot, foot + new Vector3(0, 0.12f, 0), radius * 1.15f, radius * 1.05f, 12, Tin * 0.6f);
        stage.Solid.Tube(foot, neck, radius * 0.62f, radius * 0.62f, 12, Tin * 0.75f);

        var onion = new MeshBuilder();
        onion.Tube(Vector3.Zero, new(0, 0.05f, 0), radius * 0.72f, radius * 0.72f, 12, Tin * 0.8f);
        onion.Tube(new(0, radius * 1.45f, 0), new(0, radius * 1.60f, 0), radius * 0.42f, radius * 0.10f, 12, Tin);
        // Dark inside, or one would look straight through between the blades.
        onion.Ball(new(0, radius * 0.75f, 0), new(radius * 0.72f), detail: 1, Hex(0x1C1F22));
        for (int i = 0; i < Blades; i++)
            AddBlade(onion, i * MathF.Tau / Blades, radius);

        var place = Matrix4x4.CreateTranslation(neck);
        stage.Props.Add(new Prop(onion, time =>
        {
            // The wind comes and goes. The angle is the sum of all speeds so far, and the sum of a wave is a wave.
            float gusts = 0.8f * MathF.Sin(time * 0.31f + foot.X);
            float angle = (time * turnsPerSecond + gusts * turnsPerSecond) * MathF.Tau;
            return Matrix4x4.CreateRotationY(angle) * place;
        }));
    }

    /// <summary>Curved like a slice of an onion, and set at a slant to catch the wind.</summary>
    static void AddBlade(MeshBuilder mesh, float angle, float radius)
    {
        const int pieces = 5;
        const float slant = 0.42f;              // radians between its inner and its outer edge
        Vector3 Point(int piece, bool isOuter)
        {
            float along = piece / (float)pieces;
            float bulge = MathF.Sin((0.18f + 0.68f * along) * MathF.PI);
            float distance = radius * bulge * (isOuter ? 1.0f : 0.84f);
            return OnCircle(angle + (isOuter ? slant : 0), distance, radius * 1.5f * along);
        }
        for (int i = 0; i < pieces; i++)
        {
            var shade = Tin * (0.85f + 0.3f * i / pieces);
            mesh.Quad(Point(i, false), Point(i, true), Point(i + 1, true), Point(i + 1, false), shade);
        }
    }
}
