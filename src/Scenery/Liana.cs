using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A woody climber that hangs between two trees. It is a value you can keep: whoever wants to climb it asks for
/// <see cref="PointAt"/> and gets exactly the line that was drawn.
/// </summary>
/// <param name="Sag">How far the middle hangs below the straight line between the ends, in meters.</param>
public sealed record Liana(Vector3 From, Vector3 To, float Sag, float Radius = 0.09f)
{
    static readonly Vector3 Wood = Hex(0x5C4A38);
    static readonly Vector3 Moss = Hex(0x4F7430);

    /// <param name="t">0 at one end, 1 at the other.</param>
    public Vector3 PointAt(float t)
    {
        // A rope that carries only itself hangs in a catenary; a parabola looks the same and is much easier.
        float hang = 4 * Sag * t * (1 - t);
        // Something that grew has bumps in it.
        float bump = 0.10f * MathF.Sin(t * 23) + 0.05f * MathF.Sin(t * 51 + 1);
        return Vector3.Lerp(From, To, t) + new Vector3(0, bump - hang, 0);
    }

    /// <param name="leafSize">In meters; 0 for a bare one.</param>
    public void Add(Stage stage, float leafSize = 0.28f, int steps = 80)
    {
        var mesh = stage.Solid;
        for (int i = 0; i < steps; i++)
        {
            float t = i / (float)steps;
            float moss = Mathematics.SmoothStep(0.25f, 0.7f, Mathematics.Noise(t * 21, From.X));
            var shade = Mix(Wood, Moss, moss).Jitter(stage.Rng, 0.10f);
            mesh.Tube(PointAt(t), PointAt(t + 1f / steps), Radius, Radius, 7, shade, caps: false);

            // A thinner one has wound itself around it.
            mesh.Tube(Winding(t), Winding(t + 1f / steps), Radius * 0.38f, Radius * 0.38f, 4, shade * 0.8f,
                caps: false);
            if (leafSize > 0 && stage.Rng.Next(3) > 0) AddLeaf(stage, Winding(t), leafSize);
        }
    }

    Vector3 Winding(float t)
    {
        float turn = t * Vector3.Distance(From, To) * 1.9f;
        return PointAt(t) + new Vector3(0, MathF.Sin(turn), MathF.Cos(turn)) * Radius * 1.25f;
    }

    static void AddLeaf(Stage stage, Vector3 at, float size)
    {
        var mesh = stage.Solid;
        var hang = new Vector3(stage.Between(-0.5f, 0.5f), -1, stage.Between(0, 0.5f));
        var tip = at + hang * size * stage.Between(0.7f, 1.3f);
        var middle = Vector3.Lerp(at, tip, 0.4f) + new Vector3(0, 0, size * 0.12f);
        var across = new Vector3(size * 0.3f, 0, 0);
        var shade = Hex(0x4E8A32).Jitter(stage.Rng, 0.25f);
        mesh.Sway = 0.5f;
        mesh.Tri(at, middle - across, tip, shade);
        mesh.Tri(at, middle + across, tip, shade * 1.15f);
        mesh.Sway = 0;
    }
}
