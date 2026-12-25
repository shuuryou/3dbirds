using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos.Tea;

/// <summary>
/// Utah teapot based on Martin Newell's Bézier control points. Revolve the body profile around Y and mirror the
/// handle and spout patches across the XY plane. The spout points along +X.
/// </summary>
public static class Teapot
{
    const int StepsAround = 32;
    const int StepsAlongCurve = 6;

    /// <summary>From the table to the top of the knob, before scaling.</summary>
    public const float Height = 3.15f;

    /// <summary>Half of the outline, as (distance from the middle, height). Spun around, it becomes the pot.</summary>
    static readonly Vector2[][] Outline =
    [
        [new(0, 3.15f), new(0.8f, 3.15f), new(0, 2.85f), new(0.2f, 2.7f)],                              // knob
        [new(0.2f, 2.7f), new(0.4f, 2.55f), new(1.3f, 2.55f), new(1.3f, 2.4f)],                         // lid
        [new(1.4f, 2.4f), new(1.3375f, 2.53125f), new(1.4375f, 2.53125f), new(1.5f, 2.4f)],             // rim
        [new(1.5f, 2.4f), new(1.75f, 1.875f), new(2, 1.35f), new(2, 0.9f)],                             // shoulder
        [new(2, 0.9f), new(2, 0.45f), new(1.5f, 0.225f), new(1.5f, 0.15f)],                             // belly
        [new(1.5f, 0.15f), new(1.5f, 0.075f), new(1.425f, 0), new(0, 0)],                               // foot
    ];

    // The handle and the spout are not round, so they need curves in both directions: four curves around, and four
    // points on each. Together that is a patch. Only the half that faces us; the other half is its mirror image.
    static readonly Vector3[][] Handle =
    [
        [new(-1.6f, 2.025f, 0), new(-1.6f, 2.025f, 0.3f), new(-1.5f, 2.25f, 0.3f), new(-1.5f, 2.25f, 0)],
        [new(-2.3f, 2.025f, 0), new(-2.3f, 2.025f, 0.3f), new(-2.5f, 2.25f, 0.3f), new(-2.5f, 2.25f, 0)],
        [new(-2.7f, 2.025f, 0), new(-2.7f, 2.025f, 0.3f), new(-3, 2.25f, 0.3f), new(-3, 2.25f, 0)],
        [new(-2.7f, 1.8f, 0), new(-2.7f, 1.8f, 0.3f), new(-3, 1.8f, 0.3f), new(-3, 1.8f, 0)],
        [new(-2.7f, 1.575f, 0), new(-2.7f, 1.575f, 0.3f), new(-3, 1.35f, 0.3f), new(-3, 1.35f, 0)],
        [new(-2.5f, 1.125f, 0), new(-2.5f, 1.125f, 0.3f), new(-2.65f, 0.9375f, 0.3f), new(-2.65f, 0.9375f, 0)],
        [new(-2, 0.9f, 0), new(-2, 0.9f, 0.3f), new(-1.9f, 0.6f, 0.3f), new(-1.9f, 0.6f, 0)],
    ];

    static readonly Vector3[][] Spout =
    [
        [new(1.7f, 1.425f, 0), new(1.7f, 1.425f, 0.66f), new(1.7f, 0.6f, 0.66f), new(1.7f, 0.6f, 0)],
        [new(2.6f, 1.425f, 0), new(2.6f, 1.425f, 0.66f), new(3.1f, 0.825f, 0.66f), new(3.1f, 0.825f, 0)],
        [new(2.3f, 2.1f, 0), new(2.3f, 2.1f, 0.25f), new(2.4f, 2.025f, 0.25f), new(2.4f, 2.025f, 0)],
        [new(2.7f, 2.4f, 0), new(2.7f, 2.4f, 0.25f), new(3.3f, 2.4f, 0.25f), new(3.3f, 2.4f, 0)],
        [new(2.8f, 2.475f, 0), new(2.8f, 2.475f, 0.25f), new(3.525f, 2.49375f, 0.25f), new(3.525f, 2.49375f, 0)],
        [new(2.9f, 2.475f, 0), new(2.9f, 2.475f, 0.15f), new(3.45f, 2.5125f, 0.15f), new(3.45f, 2.5125f, 0)],
        [new(2.8f, 2.4f, 0), new(2.8f, 2.4f, 0.15f), new(3.2f, 2.4f, 0.15f), new(3.2f, 2.4f, 0)],
    ];

    /// <summary>White, so that the tint of the drawing decides the color.</summary>
    public static MeshBuilder Build()
    {
        var mesh = new MeshBuilder();
        foreach (var curve in Outline)
        {
            mesh.AddSurface(StepsAround, StepsAlongCurve, (u, v) =>
            {
                var onOutline = Bezier(curve, Vector2.Lerp, v);
                return Mathematics.OnCircle(-u * MathF.Tau, onOutline.X, onOutline.Y);
            }, White);
        }
        foreach (var part in new[] { Handle, Spout })
        {
            // Seven rows make two patches: the last row of one is the first of the next, so they join without a seam.
            AddPatch(mesh, part[0..4]);
            AddPatch(mesh, part[3..7]);
        }
        return mesh;
    }

    static Vector3 White(float u, float v, Vector3 normal) => Vector3.One;

    /// <summary>
    /// A curve through points that are themselves on curves: first find the place v on each of the four rows, then
    /// treat those four points as a curve of their own.
    /// </summary>
    static void AddPatch(MeshBuilder mesh, Vector3[][] rows)
    {
        Vector3 At(float along, float around)
        {
            var across = rows.Select(row => Bezier(row, Vector3.Lerp, around)).ToArray();
            return Bezier(across, Vector3.Lerp, along);
        }
        var mirror = new Vector3(1, 1, -1);
        mesh.AddSurface(StepsAlongCurve + 2, StepsAlongCurve, At, White);
        // A mirror image is inside out, and running through it backward turns it right again.
        mesh.AddSurface(StepsAlongCurve + 2, StepsAlongCurve, (along, around) => At(along, 1 - around) * mirror, White);
    }

    /// <summary>
    /// De Casteljau's way to walk a Bezier curve, found at a car factory: go a share t from each point to the next.
    /// That leaves three points. Do it again: two. And again: one, and that is the place on the curve.
    /// </summary>
    static T Bezier<T>(T[] points, Func<T, T, float, T> lerp, float t)
    {
        var ab = lerp(points[0], points[1], t);
        var bc = lerp(points[1], points[2], t);
        var cd = lerp(points[2], points[3], t);
        return lerp(lerp(ab, bc, t), lerp(bc, cd, t), t);
    }
}
