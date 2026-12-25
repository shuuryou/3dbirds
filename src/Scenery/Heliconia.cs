using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The lobster-claw flower: a zigzag of red boats with yellow edges, hung from a bent stalk. Hummingbirds drink from
/// them, and frogs bathe in them.
/// </summary>
public static class Heliconia
{
    static readonly Vector3 Red = Hex(0xCE2B1E);
    static readonly Vector3 Yellow = Hex(0xE8B928);
    static readonly Vector3 Stalk = Hex(0x5E8E38);

    /// <param name="height">Up to where the stalk bends over, in meters.</param>
    /// <param name="bracts">How many boats, alternately left and right.</param>
    public static void Add(Stage stage, Vector3 at, float height, int bracts)
    {
        var mesh = stage.Solid;
        mesh.Sway = 0.4f;
        var top = at + new Vector3(0.12f * height, height, 0);
        var bend = top + new Vector3(0.16f, 0.06f, 0.05f);
        mesh.Tube(at, top, 0.025f, 0.02f, 5, Stalk, caps: false);
        mesh.Tube(top, bend, 0.02f, 0.02f, 5, Stalk, caps: false);

        var point = bend;
        for (int i = 0; i < bracts; i++)
        {
            int side = i % 2 * 2 - 1;
            float size = 0.30f * (1 - 0.6f * i / bracts);
            var next = point + new Vector3(side * 0.03f, -0.115f, 0);
            mesh.Tube(point, next, 0.018f, 0.016f, 4, Red, caps: false);
            var tip = point + new Vector3(side * size, size * 0.42f, 0.02f);
            var front = new Vector3(0, 0, 0.05f);
            var red = Red.Jitter(stage.Rng, 0.12f);
            mesh.Tri(point + front, next, tip, red, red, Yellow);
            mesh.Tri(point - front, next, tip, red * 0.8f, red * 0.8f, Yellow);
            mesh.Tri(point + front, point - front, tip, Yellow, Yellow, Yellow);
            point = next;
        }
        mesh.Sway = 0;
    }
}
