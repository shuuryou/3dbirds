using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Tea;

/// <summary>
/// A tortoise, as a puppet: a stiff shell with a leg at each corner, and a neck that is built again every frame. It
/// faces +Z with the ground at height 0. One unit is the length of the shell.
/// </summary>
sealed class Tortoise : IDisposable
{
    const float ShellBottom = 0.20f;
    const float ShellHeight = 0.47f;
    const float HalfWidth = 0.375f;
    const float HalfLength = 0.50f;
    const float ShareOnGround = 0.76f;      // of each step: slow animals keep three feet on the ground
    const float NeckLength = 0.36f;

    static readonly Vector3 Skin = Hex(0x7E7354);
    static readonly Vector3 PaleSkin = Hex(0xA4976E);
    static readonly Vector3 Horn = Hex(0x40351F);
    static readonly Vector3 Amber = Hex(0xA98648);

    /// <summary>The highest place of the shell, where the tray stands.</summary>
    public const float Top = ShellBottom + ShellHeight + 0.02f;

    /// <summary>In shell lengths: how far it moves in one cycle of its four legs.</summary>
    public const float StepLength = 0.46f;

    readonly FlexibleMesh _shell = new();
    readonly FlexibleMesh _leg = new();
    readonly FlexibleMesh _head = new();
    readonly FlexibleMesh _neck = new();
    readonly float[] _extraLift = new float[4];

    // ---- What the script sets ------------------------------------------------------------------------------

    /// <summary>Runs from 0 to 1 through one cycle of the four legs.</summary>
    public float StepPhase { get; set; }

    /// <summary>0 stands, 1 walks.</summary>
    public float WalkShare { get; set; }

    /// <summary>0 has the head inside the shell, 1 is an ordinary neck, 1.4 as long as it gets.</summary>
    public float NeckOut { get; set; } = 1;

    /// <summary>Radians: where the head points, to its left and up. The neck bends along.</summary>
    public float HeadYaw { get; set; }
    public float HeadPitch { get; set; }

    /// <summary>1 has the eyes open. It blinks with all the time in the world.</summary>
    public float EyesOpen { get; set; } = 1;

    public Tortoise()
    {
        _shell.Reshape(BuildShell);
        _leg.Reshape(BuildLeg);
        _head.Reshape(BuildHead);
        Reshape();
    }

    /// <summary>Lifts one foot higher than usual, over something that lies in the way.</summary>
    /// <param name="leg">0 and 1 are the front left and right, 2 and 3 the hind ones.</param>
    public void Lift(int leg, float height) => _extraLift[leg] = height;

    // ---- The shell ----------------------------------------------------------------------------------------

    /// <summary>
    /// The plates of the shell: a row of five along the back, four on each side, and small ones all around the rim. As
    /// (left, forward) on the shell as seen from above, where the rim is at distance 1.
    /// </summary>
    static readonly Vector2[] Plates = [.. MiddlePlates()];

    static IEnumerable<Vector2> MiddlePlates()
    {
        foreach (float forward in new[] { -0.72f, -0.37f, 0, 0.37f, 0.72f })
            yield return new(0, forward);
        foreach (int side in new[] { -1, 1 })
        {
            foreach (float forward in new[] { -0.55f, -0.19f, 0.19f, 0.55f })
                yield return new(side * (0.70f - 0.26f * MathF.Abs(forward)), forward * 1.12f);
        }
        const int rim = 24;
        for (int i = 0; i < rim; i++)
        {
            var (sin, cos) = MathF.SinCos((i + 0.5f) * MathF.Tau / rim);
            yield return new Vector2(cos, sin) * 1.06f;
        }
    }

    /// <summary>
    /// How far a place is from the border of its plate. Every place belongs to the nearest middle, and on a border two
    /// middles are equally near. So the difference between the two distances is 0 exactly there. The same trick
    /// (Voronoi) makes cracked mud, soap bubbles and giraffes.
    /// </summary>
    static float FromBorder(Vector2 place)
    {
        float nearest = float.MaxValue;
        float second = float.MaxValue;
        foreach (var plate in Plates)
        {
            float distance = Vector2.Distance(place, plate);
            if (distance < nearest) (nearest, second) = (distance, nearest);
            else second = MathF.Min(second, distance);
        }
        return second - nearest;
    }

    static void BuildShell(MeshBuilder mesh)
    {
        // u goes around, v from the top to the rim. Each plate is a low hill, and the borders are the valleys.
        mesh.AddSurface(120, 44,
            (u, v) => ShellAt(OnDisc(u, v)),
            (u, v, _) =>
            {
                float inside = FromBorder(OnDisc(u, v));
                var plate = Mix(Horn, Amber, SmoothStep(0.025f, 0.09f, inside));
                return Mix(plate, Horn * 1.25f, 0.75f * SmoothStep(0.17f, 0.30f, inside));     // a dark heart
            });
        // The belly: the same outline, nearly flat, a little smaller.
        mesh.Ball(new(0, ShellBottom + 0.03f, 0), new(HalfWidth * 0.93f, 0.085f, HalfLength * 0.93f), detail: 3,
            Hex(0xB59C64));
        mesh.Tube(new(0, ShellBottom + 0.02f, -HalfLength * 0.90f), new(0, ShellBottom - 0.06f, -HalfLength - 0.07f),
            0.045f, 0.008f, 7, Skin);
    }

    static Vector2 OnDisc(float u, float v)
    {
        var (sin, cos) = MathF.SinCos(-u * MathF.Tau);
        return new Vector2(cos, sin) * v;
    }

    /// <summary>
    /// The disc is wrapped over the shell the way one peels an orange: distance on the disc becomes an angle from the
    /// top. Without that, the steep sides would get only the outermost plates, and those pulled long.
    /// </summary>
    static Vector3 ShellAt(Vector2 place)
    {
        float fromTop = MathF.Min(place.Length(), 1);
        var direction = place / MathF.Max(place.Length(), 1e-4f);
        var (sin, cos) = MathF.SinCos(fromTop * MathF.PI / 2);
        // The powers make it boxier than half a ball, with room for a tray on top.
        float outward = MathF.Pow(MathF.Max(sin, 0), 0.86f);
        float up = MathF.Pow(MathF.Max(cos, 0), 0.74f);
        float bump = 0.016f * SmoothStep(0, 0.13f, FromBorder(place));
        float flare = 1 + 0.07f * SmoothStep(0.80f, 1, fromTop);
        return new Vector3(
            direction.X * (outward * HalfWidth * flare + bump * sin),
            ShellBottom + 0.02f + up * ShellHeight * 0.96f + bump * cos,
            direction.Y * (outward * HalfLength * flare + bump * sin));
    }

    // ---- Legs ---------------------------------------------------------------------------------------------

    /// <summary>From the hip at the origin straight down: a small elephant's leg, with nails.</summary>
    static void BuildLeg(MeshBuilder mesh)
    {
        Vector3[] spine = [new(0, 0.05f, 0), new(0, -0.06f, 0.01f), new(0, -0.16f, 0.005f), new(0, -0.235f, 0.015f),
            new(0, -0.25f, 0.015f)];
        Vector2[] radii = [new(0.040f, 0.045f), new(0.076f, 0.084f), new(0.066f, 0.072f), new(0.078f, 0.086f),
            new(0.060f, 0.066f)];
        mesh.AddLoft(spine, radii, sides: 12, Vector3.UnitX, (along, up) =>
            Mix(Skin, PaleSkin, SmoothStep(0.35f, 0.75f, Noise(along * 11, up * 4 + 9))));
        for (int nail = 0; nail < 4; nail++)
        {
            float x = (nail - 1.5f) * 0.034f;
            mesh.Tube(new(x, -0.215f, 0.080f), new(x * 1.15f, -0.248f, 0.118f), 0.016f, 0.005f, 5, Hex(0xD8CDB0));
        }
    }

    static Vector3 HipOf(int leg) => new(
        (leg % 2 == 0 ? 1 : -1) * HalfWidth * 0.66f, ShellBottom + 0.05f, (leg < 2 ? 1 : -1) * HalfLength * 0.62f);

    /// <summary>
    /// A foot on the ground moves back exactly as fast as the tortoise moves forward; then it swings to the front
    /// through the air. The leg has no joints, it only turns about the hip.
    /// </summary>
    Matrix4x4 LegPlace(int leg)
    {
        const float length = 0.25f;
        // One foot after the other: hind left, front left, hind right, front right.
        float[] order = [0.25f, 0.75f, 0, 0.5f];
        float phase = (StepPhase + order[leg]) % 1;
        float reach = StepLength * ShareOnGround;
        bool isDown = phase < ShareOnGround;
        float swing = isDown ? 0 : (phase - ShareOnGround) / (1 - ShareOnGround);
        float forward = isDown ? reach * (0.5f - phase / ShareOnGround) : reach * (SmoothStep(0, 1, swing) - 0.5f);
        float lift = isDown ? 0 : 0.055f * MathF.Sin(swing * MathF.PI);
        float angle = -MathF.Asin(Math.Clamp(forward * WalkShare / length, -0.8f, 0.8f));
        // A stiff leg that is turned does not reach as far down; the hip gives way by as much.
        float sink = length * (1 - MathF.Cos(angle));
        float splay = (leg % 2 == 0 ? 1 : -1) * 0.13f;
        return Matrix4x4.CreateRotationZ(splay) * Matrix4x4.CreateRotationX(angle - _extraLift[leg] * 3.2f)
            * Matrix4x4.CreateTranslation(HipOf(leg)
                + new Vector3(0, lift * WalkShare - sink + _extraLift[leg] * 0.55f, 0));
    }

    /// <summary>The middle of the sole of a foot, in shell lengths.</summary>
    public Vector3 Sole(int leg) => Vector3.Transform(new Vector3(0, -0.25f, 0.015f), LegPlace(leg));

    // ---- Neck and head ------------------------------------------------------------------------------------

    static readonly Vector3 NeckRoot = new(0, ShellBottom + 0.10f, HalfLength * 0.72f);

    /// <summary>Where the middle of the head is. The more it turns, the more the neck goes round with it.</summary>
    public Vector3 Head
    {
        get
        {
            float reach = NeckLength * NeckOut;
            float turn = HeadYaw * 0.62f;
            float rise = 0.38f + HeadPitch * 0.55f;
            var way = new Vector3(MathF.Sin(turn) * MathF.Cos(rise), MathF.Sin(rise),
                MathF.Cos(turn) * MathF.Cos(rise));
            return NeckRoot + way * reach;
        }
    }

    /// <summary>Call after changing the neck or the head, once per frame.</summary>
    public void Reshape() => _neck.Reshape(mesh =>
    {
        var head = Head;
        var facing = HeadForward;
        var middle = Vector3.Lerp(NeckRoot, head, 0.55f) + new Vector3(0, -0.018f * NeckOut, 0.03f * NeckOut);
        mesh.AddLoft([NeckRoot - new Vector3(0, 0, 0.12f), NeckRoot, middle, head - facing * 0.035f, head],
            [new(0.085f, 0.080f), new(0.078f, 0.074f), new(0.056f, 0.056f), new(0.056f, 0.056f), new(0.045f, 0.045f)],
            sides: 12, Vector3.UnitX, (along, up) =>
                Mix(Skin, PaleSkin, SmoothStep(0.2f, 0.8f, 0.5f + 0.5f * MathF.Sin(along * 62) - 0.3f * up)));
    });

    Vector3 HeadForward => new(
        MathF.Sin(HeadYaw) * MathF.Cos(HeadPitch), MathF.Sin(HeadPitch), MathF.Cos(HeadYaw) * MathF.Cos(HeadPitch));

    /// <summary>Around its own middle, looking along +Z.</summary>
    static void BuildHead(MeshBuilder mesh)
    {
        Vector3[] spine = [new(0, 0.002f, -0.075f), new(0, 0.010f, -0.02f), new(0, 0.006f, 0.045f),
            new(0, -0.008f, 0.095f), new(0, -0.022f, 0.118f)];
        Vector2[] radii = [new(0.035f, 0.035f), new(0.076f, 0.066f), new(0.070f, 0.062f), new(0.046f, 0.046f),
            new(0.016f, 0.018f)];
        mesh.AddLoft(spine, radii, sides: 16, Vector3.UnitX, (along, up) =>
            along > 0.86f ? Hex(0x5E5238) : Mix(Skin, PaleSkin, up < -0.2f ? 0.9f : 0.35f));
        // A mouth that has never hurried and does not intend to.
        mesh.Hose([new(-0.050f, -0.022f, 0.062f), new(-0.030f, -0.026f, 0.098f), new(0, -0.030f, 0.114f),
            new(0.030f, -0.026f, 0.098f),
            new(0.050f, -0.022f, 0.062f)], [0.005f, 0.005f, 0.005f, 0.005f, 0.005f], sides: 4, Hex(0x3A3222));
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Ball(EyeOf(side), new(0.021f), detail: 2, Hex(0x14110E));
            mesh.Ball(EyeOf(side) + new Vector3(side * 0.013f, 0.010f, 0.010f), new(0.006f), detail: 1, Hex(0xFFFFFF));
        }
    }

    static Vector3 EyeOf(int side) => new(side * 0.057f, 0.026f, 0.045f);

    // ---- On stage -----------------------------------------------------------------------------------------

    /// <param name="body">From shell lengths to the world, for the shell and everything that is on it.</param>
    /// <param name="ground">The same without the swaying of the shell, for the legs, because the lawn does not
    /// sway.</param>
    public void Draw(Renderer renderer, Matrix4x4 body, Matrix4x4 ground)
    {
        _shell.Draw(renderer, body);
        for (int leg = 0; leg < 4; leg++)
            _leg.Draw(renderer, LegPlace(leg) * ground);
        _neck.Draw(renderer, body);
        var headPlace = Matrix4x4.CreateFromYawPitchRoll(HeadYaw, -HeadPitch, 0) * Matrix4x4.CreateTranslation(Head)
            * body;
        _head.Draw(renderer, headPlace);
        foreach (int side in new[] { -1, 1 })
        {
            // The lid is a slightly larger ball that sinks over the eye.
            var lid = EyeOf(side) + new Vector3(-side * 0.003f, 0.024f * EyesOpen, 0);
            renderer.DrawBall(Matrix4x4.CreateScale(0.0235f) * Matrix4x4.CreateTranslation(lid) * headPlace,
                new Vector4(Skin * 0.9f, 1));
        }
    }

    public void Dispose()
    {
        _shell.Dispose();
        _leg.Dispose();
        _head.Dispose();
        _neck.Dispose();
    }
}
