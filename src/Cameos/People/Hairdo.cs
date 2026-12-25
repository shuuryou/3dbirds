using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.People;

/// <summary>
/// Hair as a second, thicker skin over the head, from which the part in front of the face has been left out. Whoever
/// looks from the other side of the river sees one white cloud with a face in it, and knows enough.
/// </summary>
static class Hairdo
{
    /// <summary>Low in the neck, where the brim of a hat does not get in its way.</summary>
    static readonly Vector3 BunPlace = new(0, -0.050f, -0.212f);

    public static void Add(MeshBuilder mesh, PersonLook look)
    {
        mesh.Glow = PersonHead.WarmthOfSkin * 0.3f;
        mesh.AddSurface(columns: 36, rows: 11,
            (u, v) => OnHair(u, v, wearsHat: look.Hat != null),
            (u, v, _) => look.Hair * Strand(u, v));
        if (look.HasBun) AddBun(mesh, look.Hair);
        mesh.Glow = 0;
        foreach (int side in new[] { -1, 1 })
            AddEar(mesh, look, side);
    }

    /// <summary>
    /// Rings around the line from the back of the head to the nose. The first ring is the hairline, the last one a
    /// point at the back.
    /// </summary>
    /// <param name="wearsHat">Then it lies flat wherever the hat is, or it would come out through the felt.</param>
    static Vector3 OnHair(float u, float v, bool wearsHat)
    {
        float around = u * MathF.Tau;                       // 0 is her left ear, a quarter turn is the top
        float up = MathF.Sin(around);
        float edge = Hairline(up);
        float fromNose = float.Lerp(edge, MathF.PI, v);     // radians
        var direction = new Vector3(
            MathF.Sin(fromNose) * MathF.Cos(around), MathF.Sin(fromNose) * up, MathF.Cos(fromNose));

        float fromEar = Vector2.Distance(new(fromNose, up), new(1.45f, 0.22f));
        float overTheEars = MathF.Exp(-5 * fromEar * fromEar);
        float waves = 0.0035f * MathF.Sin(around * 7 + fromNose * 5);
        float thickness = 0.016f + 0.030f * overTheEars + waves;
        // It does not begin with a step but grows out of the skin.
        float growsIn = SmoothStep(-0.12f, 0.16f, fromNose - edge);
        var hair = PersonHead.OnHead(direction, thickness * growsIn);
        if (!wearsHat) return hair;
        var pressedFlat = PersonHead.OnHead(direction, 0.003f * growsIn);
        return Vector3.Lerp(hair, pressedFlat, FeltHat.CoverAt(hair));
    }

    /// <summary>
    /// How far from the nose the hair begins, in radians: close by on the forehead, just in front of the ears, and from
    /// there around behind them to the neck, because it is pinned up.
    /// </summary>
    static float Hairline(float up) =>
        up > 0 ? float.Lerp(1.04f, 0.66f, up) : float.Lerp(1.04f, 2.05f, SmoothStep(0, 0.62f, -up));

    /// <summary>A little darker in between, as if it had been combed back.</summary>
    static float Strand(float u, float v) => 0.965f + 0.035f * MathF.Sin(u * MathF.Tau * 14 + v * 4);

    /// <summary>The upper half is under the hair. Below it hangs a pearl that she got from somebody long ago.</summary>
    static void AddEar(MeshBuilder mesh, PersonLook look, int side)
    {
        var place = PersonHead.OnHead(new(side, -0.20f, -0.02f), lift: 0.004f);
        mesh.Glow = PersonHead.WarmthOfSkin;
        mesh.Ball(place, new(0.018f, 0.036f, 0.026f), detail: 2, Paint.Mix(look.Skin, look.Cheeks, 0.30f));
        mesh.Glow = 0;
        if (look.HasPearls) mesh.Ball(place + new Vector3(side * 0.006f, -0.042f, 0.006f), new(0.0115f), detail: 1,
            Paint.Hex(0xFFFBF2));
    }

    /// <summary>
    /// A bun is a plait that goes around in circles: rings that get smaller toward the end, one behind the other.
    /// </summary>
    static void AddBun(MeshBuilder mesh, Vector3 hair)
    {
        var backward = Vector3.Normalize(new Vector3(0, 0.05f, -1));
        mesh.AddLoft(
            [BunPlace - backward * 0.060f, BunPlace - backward * 0.02f, BunPlace + backward * 0.022f,
                BunPlace + backward * 0.052f, BunPlace + backward * 0.066f],
            [new(0.056f), new(0.082f), new(0.076f), new(0.042f), new(0.004f)],
            sides: 16, Vector3.UnitX, (along, _) => hair * (along * 4 % 1 < 0.22f ? 0.88f : 0.99f));
    }
}
