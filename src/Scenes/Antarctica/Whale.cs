using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Antarctica;

/// <summary>
/// A humpback, far out, once in a while. All we ever see of a whale is a back that rolls through the surface, and that
/// is what this is: a slowly turning wheel, most of it under water, with a back on its rim, a small fin, and at the
/// end the tail. Nobody has built the rest.
/// </summary>
static class Whale
{
    const float RoundSeconds = 41;          // from one breath to the next
    const float RollSeconds = 8.5f;         // of which it can be seen
    const float Radius = 9;                 // meters, of the wheel
    const float AboveWater = 1.25f;
    const float RollAngle = 2.5f;           // radians that the wheel turns meanwhile

    static readonly Vector3 Skin = Hex(0x59626C);
    static readonly Vector3 Belly = Hex(0x2B3138);

    /// <param name="at">Where it comes up. It swims to the left.</param>
    public static void Add(Stage stage, Vector3 at)
    {
        var hub = at - new Vector3(0, Radius - AboveWater, 0);
        stage.Props.Add(new Prop(BuildWheel(), time =>
        {
            float share = Math.Clamp(Round(time) * RoundSeconds / RollSeconds, 0, 1);
            var turn = Matrix4x4.CreateRotationZ((share - 0.5f) * RollAngle);
            // It moves on a little while it breathes, and next time it is somewhere else.
            float along = -7 * share + 9 * MathF.Sin(MathF.Floor(time / RoundSeconds) * 2.4f);
            return turn * Matrix4x4.CreateTranslation(hub + new Vector3(along, share >= 1 ? -5 : 0, 0));
        }, SurfaceKind.Glossy));

        var puff = new MeshBuilder();
        puff.Ball(new(0, 1.6f, 0), new(0.75f, 1.7f, 0.75f), detail: 2, Hex(0xF2F7FC));
        puff.Ball(new(0.4f, 2.7f, 0), new(1.0f, 1.0f, 0.9f), detail: 2, Hex(0xF2F7FC));
        stage.Props.Add(new Prop(puff, time =>
        {
            float age = Round(time) * RoundSeconds - 1.3f;          // seconds since it breathed out
            float grown = 0.25f + 1.05f * (1 - MathF.Exp(-2.2f * MathF.Max(age, 0)));
            float along = -1.5f + 9 * MathF.Sin(MathF.Floor(time / RoundSeconds) * 2.4f) + 0.2f * age;
            return Matrix4x4.CreateScale(grown, grown, grown)
                * Matrix4x4.CreateTranslation(at + new Vector3(along, 0.8f, 0));
        }, SurfaceKind.Halo, time =>
        {
            float age = Round(time) * RoundSeconds - 1.3f;
            float opacity = 0.8f * SmoothStep(0, 0.25f, age) * SmoothStep(4.2f, 0.9f, age);
            return new Vector4(1, 1, 1, opacity);
        }));
    }

    /// <summary>0 when it comes up, 1 when it is time for the next breath. The first one is 12 seconds away.</summary>
    static float Round(float time)
    {
        float rounds = (time - 12) / RoundSeconds;
        return rounds - MathF.Floor(rounds);
    }

    /// <summary>The top of the wheel at angle 0; the head is on the left, so it goes first.</summary>
    static MeshBuilder BuildWheel()
    {
        var mesh = new MeshBuilder();
        Vector3 OnRim(float angle, float radius) => new(MathF.Sin(angle) * radius, MathF.Cos(angle) * radius, 0);

        const int joints = 15;
        var spine = new Vector3[joints];
        var radii = new Vector2[joints];
        for (int i = 0; i < joints; i++)
        {
            float share = i / (joints - 1f);
            // Round in front, thickest behind the head, and then ever thinner until the tail begins.
            // (The sine of pi comes out a hair below zero, and a power of that is not a number.)
            float swell = MathF.Max(MathF.Sin(MathF.PI * MathF.Pow(share, 0.75f)), 0);
            float thick = 0.12f + 1.4f * MathF.Pow(swell, 0.75f);
            // The head stays low. If the top of it ran along the rim like the back, it would end in a square corner.
            float bowed = 1.3f * SmoothStep(0.40f, 0, share);
            spine[i] = OnRim(-0.80f + 1.66f * share, Radius - thick - bowed);
            radii[i] = new Vector2(thick * 1.1f, thick);
        }
        mesh.AddLoft(spine, radii, sides: 18, -Vector3.UnitZ, (_, up) => Mix(Belly, Skin, 0.5f + 0.5f * up));

        // The small fin on the hump that gave it its name: long at the foot, thin, and bent back.
        Vector3[] fin = [OnRim(0.25f, Radius - 0.25f), OnRim(0.27f, Radius + 0.10f), OnRim(0.30f, Radius + 0.36f)];
        Vector2[] finRadii = [new(0.75f, 0.16f), new(0.36f, 0.10f), new(0.03f, 0.02f)];
        mesh.AddLoft(fin, finRadii, sides: 10, Vector3.UnitX, (_, _) => Skin);

        foreach (int side in new[] { -1, 1 })                       // the tail, broad as a boat
        {
            var root = OnRim(0.80f, Radius - 0.1f);
            var front = OnRim(0.86f, Radius + 0.1f) + new Vector3(0, 0, side * 1.2f);
            var tip = OnRim(1.02f, Radius + 0.4f) + new Vector3(0, 0, side * 2.3f);
            var notch = OnRim(0.97f, Radius + 0.1f);
            mesh.Tri(root, front, notch, Skin * 1.2f);
            mesh.Tri(front, tip, notch, Skin * 1.2f);
        }
        return mesh;
    }
}
