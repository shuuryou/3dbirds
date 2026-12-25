using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A palm: a thin, ringed trunk and a tuft of feather-shaped leaves. Without a trunk it is young.</summary>
public static class Palm
{
    static readonly Vector3 Trunk = Hex(0x8A7F70);
    static readonly Vector3 CrownShaft = Hex(0x7C9A4A);     // the smooth green part below the leaves

    /// <param name="height">Of the trunk, in meters.</param>
    /// <param name="frondLength">In meters.</param>
    /// <param name="lean">How far the top is off to the side, in meters; they lean out over water.</param>
    /// <param name="leaflets">Per side of each frond. 14 for nearby, 7 in the distance.</param>
    public static void Add(Stage stage, Vector3 at, float height, float frondLength, Vector3 color, float lean = 0,
        int fronds = 13, int leaflets = 12)
    {
        var mesh = stage.Solid;
        var top = at + new Vector3(lean, height, 0);
        if (height > 0.5f)
        {
            // It starts out leaning and then straightens up.
            Vector3[] bends = [at - new Vector3(0, 0.2f, 0), at + new Vector3(lean * 0.55f, height * 0.4f, 0), top];
            float radius = 0.045f + height * 0.011f;
            const int pieces = 9;
            for (int i = 0; i < pieces; i++)
            {
                var low = PointOnCurve(bends, i * 2f / pieces);
                var high = PointOnCurve(bends, (i + 1) * 2f / pieces);
                bool isGreen = i == pieces - 1;
                var shade = isGreen ? CrownShaft : Trunk.Jitter(stage.Rng, 0.10f);
                mesh.Tube(low, high, radius * (isGreen ? 1.15f : 1), radius * 0.92f, 6, shade, caps: false);
            }
        }

        for (int i = 0; i < fronds; i++)
        {
            float yaw = i * 2.4f + stage.Between(-0.2f, 0.2f);
            float rise = float.Lerp(1.25f, -0.35f, i / (fronds - 1f)) + stage.Between(-0.1f, 0.1f);
            AddFrond(stage, top, yaw, rise, frondLength * stage.Between(0.85f, 1.1f), color.Jitter(stage.Rng, 0.14f),
                leaflets);
        }
        mesh.Sway = 0;
    }

    /// <summary>A bent rib with narrow leaflets on both sides that hang down a little, one triangle each.</summary>
    static void AddFrond(Stage stage, Vector3 root, float yaw, float rise, float length, Vector3 color, int leaflets)
    {
        const float droop = 1.5f;                               // radians, from root to tip
        var mesh = stage.Solid;
        mesh.Sway = 0.8f;
        var sideways = new Vector3(-MathF.Sin(yaw), 0, MathF.Cos(yaw));
        var point = root;
        for (int i = 0; i < leaflets; i++)
        {
            float along = i / (float)leaflets;
            float angle = rise - droop * along;
            var ahead = new Vector3(MathF.Cos(yaw) * MathF.Cos(angle), MathF.Sin(angle),
                MathF.Sin(yaw) * MathF.Cos(angle));
            var next = point + ahead * (length / leaflets);
            var halfRib = new Vector3(0, 0.022f * (1.2f - along) * length / 3, 0);
            mesh.Tri(point - halfRib, point + halfRib, next, color * 0.8f);

            // Longest in the middle of the frond, none at the stalk.
            float reach = length * 0.30f * MathF.Sin(MathF.PI * MathF.Pow(along * 0.9f + 0.08f, 0.7f));
            foreach (int side in new[] { -1, 1 })
            {
                if (along < 0.10f) continue;
                var tip = point + sideways * (side * reach) + ahead * reach * 0.55f
                    - new Vector3(0, reach * stage.Between(0.25f, 0.55f), 0);
                var rootWidth = ahead * (length / leaflets * 0.62f);
                var shade = color * (side < 0 ? 0.92f : 1.06f);
                mesh.Tri(point, point + rootWidth, tip, shade, shade, shade * 1.15f);
            }
            point = next;
        }
    }
}
