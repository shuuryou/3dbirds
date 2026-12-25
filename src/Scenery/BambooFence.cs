using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>Poles tied together with palm rope. It keeps nobody out; it only says please.</summary>
static class BambooFence
{
    /// <param name="from">One end, as (x, z). <paramref name="to"/> is the other.</param>
    /// <param name="perches">Receives the places on the top rail.</param>
    public static void Add(Stage stage, Vector2 from, Vector2 to, List<Perch> perches)
    {
        const int poles = 17;
        const float height = 1.0f;
        var mesh = stage.Solid;
        var bamboo = Hex(0xB5A860);
        Vector3 At(float t, float up) =>
            stage.OnGround(float.Lerp(from.X, to.X, t), float.Lerp(from.Y, to.Y, t)) + new Vector3(0, up, 0);

        for (int i = 0; i < poles; i++)
        {
            float t = i / (poles - 1f);
            bool isPost = i % 4 == 0;
            if (isPost) mesh.Tube(At(t, -0.2f), At(t, height + 0.14f), 0.06f, 0.055f, 6, Hex(0x7A5F48));
            else mesh.Tube(At(t, -0.2f), At(t, height * 0.93f), 0.032f, 0.03f, 6, bamboo.Jitter(stage.Rng, 0.14f));
        }
        for (int i = 0; i < poles - 1; i++)
        {
            float left = i / (poles - 1f);
            float right = (i + 1) / (poles - 1f);
            foreach (float up in new[] { 0.35f, 0.72f, height })
                mesh.Tube(At(left, up), At(right, up), 0.035f, 0.035f, 6, bamboo, caps: false);
        }
        var rail = Enumerable.Range(0, poles).Select(i => At(i / (poles - 1f), height + 0.035f));
        new PerchRow(rail, new Vector3(0, 0, 1)).AddPerches(perches, gap: 0.56f);
    }
}
