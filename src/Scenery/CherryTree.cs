using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>The cherry that all of Japan waits for: it flowers for one week, before it has a single leaf.</summary>
public static class CherryTree
{
    static readonly Vector3 Bark = Hex(0x4B3E3C);

    /// <param name="tufts">For the whole crown; 2 triangles each. A tree in the distance needs a few hundred.</param>
    /// <param name="depth">0 is nearly white, 1 a deep pink.</param>
    public static void Add(Stage stage, Vector3 at, float height, int tufts, float depth, List<Perch>? perches = null)
    {
        const int clouds = 9;
        var mesh = stage.Solid;
        var fork = at + new Vector3(stage.Between(-0.3f, 0.3f), height * 0.27f, 0);
        mesh.Tube(at - new Vector3(0, 0.3f, 0), fork, height * 0.045f, height * 0.032f, 8, Bark);

        var crown = at + new Vector3(0, height * 0.55f, 0);
        float turn = stage.Between(0, MathF.Tau);
        // Fewer tufts are larger tufts, so that the crown stays closed.
        float size = height * 0.75f / MathF.Sqrt(tufts);
        for (int i = 0; i < clouds; i++)
        {
            float up = i / (clouds - 1f);
            float fromTrunk = height * 0.46f * MathF.Sqrt(1 - up * up);
            var center = at + OnCircle(turn + i * 2.4f, fromTrunk, height * (0.44f + 0.38f * up));
            var bend = Vector3.Lerp(fork, center, 0.55f) - new Vector3(0, height * 0.03f, 0);
            mesh.Tube(fork, bend, height * 0.022f, height * 0.015f, 6, Bark, caps: false);
            mesh.Tube(bend, center, height * 0.015f, height * 0.006f, 5, Bark, caps: false);
            var radii = new Vector3(0.24f, 0.15f, 0.24f) * height * stage.Between(0.85f, 1.15f);
            Blossom.AddCloud(stage, center, radii, tufts / clouds, size, crown, depth);
            if (perches != null) AddPerches(stage, center, radii, perches);
        }
        if (perches != null)
            stage.Obstacles.Add(new Obstacle(crown, new Vector3(0.6f, 0.36f, 0.6f) * height));
    }

    static void AddPerches(Stage stage, Vector3 center, Vector3 radii, List<Perch> perches)
    {
        for (int i = 0; i < 3; i++)
        {
            var outward = Vector3.Normalize(
                new Vector3(stage.Between(-1, 1), stage.Between(0.4f, 1), stage.Between(0.2f, 1)));
            var spot = center + outward * radii * 0.92f;
            perches.Add(new Perch(spot, outward) { Sheds = true });
            // The twig that it sits on.
            stage.Solid.Tube(center, spot, 0.03f, 0.018f, 4, Bark, caps: false);
        }
    }
}
