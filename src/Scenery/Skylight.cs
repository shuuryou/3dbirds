using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A little glass house over a stairwell or a workshop. Somebody is still at work below, so after dark it glows, and
/// it lights the wet roof around it with a <see cref="Lamp"/> of its own.
/// </summary>
public static class Skylight
{
    static readonly Vector3 Frame = Hex(0x2E3A3A);
    static readonly Vector3 Light = Hex(0xFFA04E);

    /// <param name="length">From left to right; the ridge runs that way.</param>
    public static void Add(Stage stage, Vector3 foot, float length, float width, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        const float curb = 0.42f;               // the low wall that keeps the water out
        float rise = width * 0.42f;
        mesh.Box(foot + new Vector3(0, curb / 2, 0), new(length + 0.24f, curb, width + 0.24f), Hex(0x55504E));

        int panes = Math.Max((int)(length / 0.72f), 2);
        var ridge = foot + new Vector3(0, curb + rise, 0);
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 Eaves(float x) => foot + new Vector3(x, curb, side * width / 2);
            Vector3 Ridge(float x) => ridge + new Vector3(x, 0, 0);
            for (int i = 0; i < panes; i++)
            {
                float left = -length / 2 + i * length / panes;
                float right = left + length / panes;
                mesh.Glow = stage.Between(0.42f, 0.80f);
                mesh.Quad(Eaves(left), Eaves(right), Ridge(right), Ridge(left), Light.Jitter(stage.Rng, 0.12f));
                mesh.Glow = 0;
                mesh.Tube(Eaves(left), Ridge(left), 0.032f, 0.032f, 4, Frame);
            }
            mesh.Tube(Eaves(length / 2), Ridge(length / 2), 0.032f, 0.032f, 4, Frame);
            mesh.Tube(Eaves(-length / 2), Eaves(length / 2), 0.045f, 0.045f, 4, Frame);
        }
        foreach (int end in new[] { -1, 1 })
        {
            var x = new Vector3(end * length / 2, 0, 0);
            var corner = foot + x + new Vector3(0, curb, 0);
            var halfWidth = new Vector3(0, 0, width / 2);
            mesh.Glow = 0.5f;
            mesh.Tri(corner - halfWidth, corner + halfWidth, ridge + x, Light);
            mesh.Glow = 0;
        }
        mesh.Tube(ridge - new Vector3(length / 2 + 0.1f, 0, 0), ridge + new Vector3(length / 2 + 0.1f, 0, 0), 0.06f,
            0.06f, 6, Frame);

        stage.Lamps.Add(new Lamp(ridge + new Vector3(0, 1.1f, 0.9f), Light, Power: 9, Reach: 9, Halo: 0));
        stage.Obstacles.Add(new Obstacle(foot, new(length / 2 + 0.4f, curb + rise + 0.2f, width / 2 + 0.4f)));
        if (perches == null) return;
        for (float x = -length / 2 + 0.4f; x < length / 2; x += 0.9f)
            perches.Add(new Perch(ridge + new Vector3(x, 0.06f, 0), Vector3.UnitY, Facing: Vector3.UnitZ));
    }
}
