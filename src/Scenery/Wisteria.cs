using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A climber as old as the house, with a trunk like a rope, and for two weeks in May the whole wall is lilac. Works
/// inside <see cref="MeshBuilder.At(Vector3, float, float, Action)"/>, on a wall that faces +Z.
/// </summary>
public static class Wisteria
{
    static readonly Vector3 Trunk = Hex(0x6E6256);
    static readonly Vector3 Leaf = Hex(0x7FA04C);
    static readonly Vector3 Pale = Hex(0xC9B4E2);
    static readonly Vector3 Deep = Hex(0x8E74BE);

    /// <param name="root">Where it comes out of the ground, at the foot of the wall.</param>
    /// <param name="branches">The points that its main branch passes, seen from the root.</param>
    /// <param name="clusters">Bunches of flowers, 24 triangles each.</param>
    public static void Add(Stage stage, Vector3 root, Vector3[] branches, int clusters)
    {
        var mesh = stage.Solid;
        Vector3[] line = [root, .. branches.Select(point => root + point)];
        float[] radii = [.. line.Select((_, i) => 0.11f - 0.08f * i / (line.Length - 1f))];
        mesh.Hose(line, radii, sides: 6, Trunk);

        for (int i = 0; i < clusters; i++)
        {
            // Nothing near the ground, where one sees the trunk: all of it wants to be seen from the bedroom.
            float place = stage.Between(1.4f, line.Length - 1);
            var branch = PointOnCurve(line, place);
            var top = branch + new Vector3(stage.Between(-0.35f, 0.35f), stage.Between(-0.12f, 0.35f),
                stage.Between(0.08f, 0.30f));
            AddBunch(mesh, top, stage.Between(0.38f, 0.72f), stage.Rng);
            for (int leaf = 0; leaf < 3; leaf++)
                AddLeaf(stage, top + new Vector3(stage.Between(-0.3f, 0.3f), stage.Between(0, 0.3f), 0.05f));
        }
        mesh.Sway = 0;
    }

    /// <summary>It flowers from the top down, so the tip of every bunch is still in bud, and darker.</summary>
    static void AddBunch(MeshBuilder mesh, Vector3 top, float length, Random rng)
    {
        var tip = top - new Vector3(0, length, 0);
        var shoulder = Vector3.Lerp(top, tip, 0.25f);
        var pale = Pale.Jitter(rng, 0.10f);
        mesh.Sway = 0.7f;
        mesh.Glow = 0.05f;
        mesh.Tube(top, shoulder, length * 0.10f, length * 0.23f, 6, pale, caps: false);
        mesh.Tube(shoulder, tip, length * 0.23f, 0, 6, pale, caps: false, endColor: Deep);
        mesh.Glow = 0;
    }

    static void AddLeaf(Stage stage, Vector3 at)
    {
        float turn = stage.Between(-0.8f, 0.8f);
        var along = new Vector3(MathF.Sin(turn), -MathF.Cos(turn), 0.3f) * 0.17f;
        var across = new Vector3(MathF.Cos(turn), MathF.Sin(turn), 0.1f) * 0.08f;
        stage.Solid.Sway = 0.5f;
        stage.Solid.Quad(at - along, at + across, at + along, at - across, Leaf.Jitter(stage.Rng, 0.2f));
    }
}
