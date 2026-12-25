using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Ghost;

/// <summary>
/// One bedsheet, double size, with two holes and a hem in blue. It still has a peg on it from the washing line.
/// <para>
/// The whole figure is one formula, see <see cref="PointAt"/>: how far around (u) and how far down (v) give a point in
/// space. There are no threads and no weights. A real simulation of cloth would be a thousand times the work, and it
/// would not know what is funny.
/// </para>
/// </summary>
sealed class Bedsheet : IDisposable
{
    const float HeadRadius = 0.37f;         // meters
    const float HeadShare = 0.28f;          // the part of the way down that lies over the head
    const int Columns = 48;
    const int Rows = 24;

    static readonly Vector3 Linen = Hex(0xEEF2FA);
    static readonly Vector3 Stripe = Hex(0x7F9CD0);
    static readonly Vector3 Wood = Hex(0xC9A070);
    static readonly Vector3 Hole = Hex(0x1B2338);
    static readonly Vector3 Blush = Hex(0xF08C96);

    readonly FlexibleMesh _cloth = new();
    readonly FlexibleMesh _holes = new();
    float _time;

    public GhostPose Pose { get; set; } = GhostPose.Float;

    /// <summary>Which way the holes look, in radians from straight ahead. A sheet can be put on the wrong way round.
    /// </summary>
    public float HolesTurned { get; set; }

    /// <summary>Meters that the hem lags behind, because the air holds it back.</summary>
    public Vector3 Trail { get; set; }

    /// <summary>Somebody is looking for the way out: a bump under the heap, as (x, z). Height in meters.</summary>
    public Vector2 BumpAt { get; set; }
    public float BumpHeight { get; set; }

    public void Reshape(float dt)
    {
        _time += dt;
        _cloth.Reshape(mesh =>
        {
            mesh.Glow = 0.10f;
            mesh.AddSurface(Columns, Rows, PointAt, (_, v, _) => IsStripe(v) ? Stripe : Linen,
                inParallel: true);
        });
        _holes.Reshape(mesh =>
        {
            foreach (int side in new[] { -1, 1 })
            {
                AddEye(mesh, side);
                AddPatch(mesh, new(side * 0.128f, 0.222f), new(0.030f, 0.020f), Blush, layer: 1);
            }
            AddMouth(mesh);
        });
    }

    /// <summary>Two at the hem, and two around the shoulders: one sees early on that this is bed linen.</summary>
    static bool IsStripe(float v) =>
        v is > 0.40f and < 0.425f or > 0.46f and < 0.505f or > 0.82f and < 0.85f or > 0.91f and < 0.945f;

    // ---- The shape ----------------------------------------------------------------------------------------

    /// <summary>
    /// Standing at the origin and looking along +Z. Each step takes the cloth as it is and changes it a little: a
    /// figure, folds, arms, a bow, and what befell it.
    /// </summary>
    /// <param name="u">Once around: 0 is in front, 0.25 its left side.</param>
    /// <param name="v">0 on the crown, 1 at the hem.</param>
    Vector3 PointAt(float u, float v)
    {
        float angle = u * MathF.Tau;
        var outward = new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle));
        float fall = Math.Clamp((v - HeadShare) / (1 - HeadShare), 0, 1);       // 0 at the neck, 1 at the hem

        var point = Hang(outward, angle, v, fall);
        point += PushByArm(angle, fall, side: 1) + PushByArm(angle, fall, side: -1);
        point = Lean(point);
        point += Trail * fall * fall;
        point = PressFlat(point, u, v);
        return Vector3.Lerp(point, InHeap(outward, angle, v), SmoothStep(0, 1, Pose.Heap));
    }

    /// <summary>A ball on top, and from there it falls down and gets wider, with more and more folds.</summary>
    Vector3 Hang(Vector3 outward, float angle, float v, float fall)
    {
        const float overTheHead = 100 * MathF.PI / 180;     // the cloth leaves the head a little below its middle
        float around = MathF.Min(v / HeadShare, 1) * overTheHead;
        float radius = HeadRadius * MathF.Sin(around);
        float neck = Pose.Height - HeadRadius + HeadRadius * MathF.Cos(overTheHead);
        float height = Pose.Height - HeadRadius + HeadRadius * MathF.Cos(around);

        float hem = 0.06f + 0.05f * MathF.Sin(angle * 5 + _time * 1.1f);
        if (fall > 0) height = float.Lerp(neck, hem, fall);
        radius += 0.16f * SmoothStep(0, 0.30f, fall) + 0.22f * fall;

        float drift = 0.9f * MathF.Sin(angle * 2 + _time * 0.7f);
        float folds = 0.17f * MathF.Sin(angle * 9 + drift) + 0.06f * MathF.Sin(angle * 13 - drift * 2 + _time * 1.6f);
        radius *= 1 + folds * SmoothStep(0, 0.8f, fall);
        return outward * radius * Pose.Width + new Vector3(0, height, 0);
    }

    /// <summary>
    /// There is no arm in the mesh. The cloth around one spot at the shoulder is simply pushed out, most in the middle
    /// and less around it, and hangs down from there.
    /// </summary>
    Vector3 PushByArm(float angle, float fall, int side)
    {
        float aside = MathF.IEEERemainder(angle - side * 1.25f, MathF.Tau) / 0.40f;
        float nearArm = MathF.Exp(-aside * aside);
        float hangs = SmoothStep(-0.04f, 0.20f, fall) * (1 - 0.80f * SmoothStep(0.20f, 0.85f, fall));
        float wave = 0.05f * MathF.Sin(_time * 2.3f + side);
        var reach = new Vector3(side * 0.62f, 0.62f * Pose.ArmsUp - 0.05f + wave, 0.38f);
        return reach * Pose.Arms * nearArm * hangs;
    }

    /// <summary>The higher up, the further forward and down. Squaring it makes a curved back instead of a
    /// plank.</summary>
    Vector3 Lean(Vector3 point)
    {
        float up = point.Y / Pose.Height;
        float bend = Pose.Bow * up * up;
        return point + new Vector3(0, -0.20f * MathF.Abs(bend) * up, 0.55f * bend) * Pose.Height * 0.6f;
    }

    /// <summary>Against a wall at Z = 0.</summary>
    Vector3 PressFlat(Vector3 point, float u, float v)
    {
        if (Pose.Flat <= 0) return point;
        float crease = 0.13f * Noise(u * 17, v * 7) * v;
        float thin = point.Z * 0.06f - crease - 0.03f;
        return new Vector3(point.X * (1 + 0.25f * Pose.Flat), point.Y, float.Lerp(point.Z, thin, Pose.Flat));
    }

    Vector3 InHeap(Vector3 outward, float angle, float v)
    {
        float edge = 1.05f + 0.16f * MathF.Sin(angle * 3 + 1) + 0.09f * MathF.Sin(angle * 7);
        var spot = outward * edge * v;
        float creases = 0.55f + 0.9f * Noise(spot.X * 4 + 9, spot.Z * 4 + 3);
        float height = 0.03f + 0.26f * (1 - v * v) * creases;
        float fromBump = Vector2.DistanceSquared(new(spot.X, spot.Z), BumpAt);
        height += BumpHeight * MathF.Exp(-fromBump / 0.07f);
        return spot + new Vector3(0, height, 0);
    }

    // ---- The face -----------------------------------------------------------------------------------------

    /// <summary>
    /// Round, and with a light in it. That small white dot is what makes the difference between an eye and an empty
    /// hole: two black holes in something white are a skull, however kind the rest of it may be.
    /// </summary>
    void AddEye(MeshBuilder mesh, int side)
    {
        var middle = new Vector2(side * 0.076f, 0.168f);
        AddPatch(mesh, middle, new Vector2(0.032f, 0.037f) * Pose.Eyes, Hole, layer: 1);
        mesh.Glow = 0.9f;
        AddPatch(mesh, middle + new Vector2(0.011f, -0.013f) * Pose.Eyes, new Vector2(0.0105f, 0.012f) * Pose.Eyes,
            Vector3.One, layer: 2);
        AddPatch(mesh, middle + new Vector2(-0.010f, 0.014f) * Pose.Eyes, new Vector2(0.005f, 0.006f) * Pose.Eyes,
            Vector3.One, layer: 2);
        mesh.Glow = 0;
    }

    /// <summary>Closed it is a line, and the smile bends that line. Open it is round, and says boo.</summary>
    void AddMouth(MeshBuilder mesh)
    {
        float open = Pose.Mouth;
        var size = new Vector2(float.Lerp(0.034f, 0.026f, open), float.Lerp(0.004f, 0.030f, open));
        AddPatch(mesh, new(0, 0.236f), size, Hole, layer: 1, bend: 0.018f * Pose.Smile * (1 - 0.6f * open));
    }

    /// <summary>
    /// A patch that lies on the cloth, so it bends with it. It is no real hole. A dark spot does the same for the eye.
    /// </summary>
    /// <param name="middle">How far around and how far down, as in <see cref="PointAt"/>.</param>
    /// <param name="layer">What lies on top of another patch has a higher number.</param>
    /// <param name="bend">How much higher its two ends are than its middle, as a share of the way down.</param>
    void AddPatch(MeshBuilder mesh, Vector2 middle, Vector2 size, Vector3 color, int layer, float bend = 0)
    {
        mesh.AddSurface(16, 3,
            (u, v) =>
            {
                // Not quite to the middle: all corners would meet there in one point, which faces no way at all.
                v = MathF.Max(v, 0.02f);
                float angle = u * MathF.Tau;
                float aside = MathF.Cos(angle) * v;
                var place = new Vector2(middle.X + HolesTurned / MathF.Tau + aside * size.X,
                    middle.Y + MathF.Sin(angle) * size.Y * v - bend * (aside * aside - 0.4f));
                float outward = place.X * MathF.Tau;
                var offTheCloth = new Vector3(MathF.Sin(outward), 0, MathF.Cos(outward)) * (0.012f * layer);
                return PointAt(place.X, place.Y) + offTheCloth;
            },
            (_, _, _) => color);
    }

    // ---- Drawing ------------------------------------------------------------------------------------------

    /// <summary>
    /// From far to near once more. What is seen through the cloth is drawn before it: the holes, if it has turned its
    /// back on us. Otherwise they come last.
    /// </summary>
    /// <param name="opacity">Of one layer. We nearly always look through two: the back and the front.</param>
    public void Draw(Renderer renderer, Matrix4x4 place, Vector3 eye, float opacity)
    {
        var looks = Vector3.TransformNormal(new(MathF.Sin(HolesTurned), 0, MathF.Cos(HolesTurned)), place);
        bool looksAtUs = Vector3.Dot(looks, eye - place.Translation) > 0;
        bool hasFace = Pose.Heap < 0.5f && Pose.Flat < 0.5f;
        if (hasFace && !looksAtUs) DrawHoles(renderer, place, opacity);
        _cloth.DrawSheer(renderer, place, new Vector4(1, 1, 1, opacity));
        if (hasFace && looksAtUs) DrawHoles(renderer, place, opacity);
    }

    void DrawHoles(Renderer renderer, Matrix4x4 place, float opacity) =>
        _holes.Draw(renderer, place, SurfaceKind.Sheer, new Vector4(1, 1, 1, MathF.Min(1, opacity * 2.4f)));

    /// <summary>
    /// The peg is solid, so it is drawn with the solid things, and it does have a shadow. So on the grass below the
    /// ghost goes the shadow of a clothes peg.
    /// </summary>
    public void DrawPeg(Renderer renderer, Matrix4x4 place)
    {
        var bite = PointAt(0.10f, 0.055f);
        var outward = Vector3.Normalize(bite - PointAt(0.10f, 0.055f + 0.10f) + new Vector3(0, 0.1f, 0));
        for (int side = -1; side <= 1; side += 2)
        {
            var spread = new Vector3(side * 0.022f, 0, 0);
            var low = Vector3.Transform(bite - outward * 0.05f + spread * 0.6f, place);
            var high = Vector3.Transform(bite + outward * 0.24f + spread * 1.7f, place);
            renderer.DrawRod(low, high, 0.027f, Wood);
        }
    }

    public void Dispose()
    {
        _cloth.Dispose();
        _holes.Dispose();
    }
}
