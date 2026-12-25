using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using Birds3D.Species;
using Birds3D.Species.Families;
using Raylib_cs;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Honeymoon;

/// <summary>
/// A gull with a profession. It stands on the stern deck in a striped jumper and rows with one oar, which looks easy
/// and takes years. Everything here is in the space of the boat: bow toward +Z.
/// </summary>
sealed class GullGondolier : IDisposable
{
    const float Size = 1.28f;               // meters per body length
    const float SecondsPerStroke = 2.3f;
    const float Reach = 0.30f;              // meters that the hands go forward and back
    const float OarLength = 4.1f;
    const float UpperArm = 0.44f;
    const float ForeArm = 0.46f;

    static readonly Vector3 White = Hex(0xF4F1EA);
    static readonly Vector3 Red = Hex(0xC8303A);
    static readonly Vector3 Black = Hex(0x232226);
    static readonly Vector3 Ash = Hex(0xB98F5C);

    /// <summary>
    /// An ordinary gull standing up straight. Its wings are busy with the oar, and drawn separately.
    /// </summary>
    internal static readonly BirdSpecies Body = Gulls.YellowLeggedGull with
    {
        Scale = Size,
        Shape = Gulls.YellowLeggedGull.Shape with
        {
            Pitch = 50,
            HeadPerched = new(0.66f, 0.24f),
            HeadTilt = 2,
            LegLength = 0.60f,
            LegRadius = 0.022f,
            TailLift = 42,
            WingLength = 0,
            HeadFeeding = null,
        },
    };

    static readonly Vector3 Feet = Gondola.OnDeck(Gondola.SternDeck, 0);
    // The "!" is safe: the shape right above here says where the head is.
    static readonly Vector3 HeadMiddle = new(0, Body.Shape.HeadPerched!.Value.X, Body.Shape.HeadPerched.Value.Y);
    internal static readonly Vector3 HatPlace = HeadMiddle + new Vector3(0, 0.125f, -0.035f);

    readonly FlexibleMesh _arms = new();
    Mesh? _hat;
    Mesh? _jumper;
    Mesh? _oar;
    float _stroke;                          // counts strokes; the push is the first half of each
    float _headYaw;

    /// <summary>Strokes at this share of its normal pace; 0 stops.</summary>
    public float Pace { get; set; } = 1;

    /// <summary>Radians to the left; the bow is at 0.</summary>
    public float HeadYawGoal { get; set; }

    /// <summary>Height of the brim of its hat above the water line of the boat, in meters.</summary>
    public static float HatHeight => Feet.Y + (Body.Shape.LegLength + HatPlace.Y) * Size;

    /// <summary>1 in the middle of the push, -1 while the oar comes back.</summary>
    public float Push => MathF.Sin(_stroke * MathF.Tau);

    public void Update(float dt)
    {
        _stroke += Pace * dt / SecondsPerStroke;
        _headYaw = Mathematics.EaseToward(_headYaw, HeadYawGoal, rate: 6, dt);
        _arms.Reshape(BuildArms);
    }

    // ---- Where everything is ------------------------------------------------------------------------------

    /// <summary>From body lengths around its middle to the boat. It leans into the push, from the ankles.</summary>
    Matrix4x4 Placement
    {
        get
        {
            float lean = 0.05f - 0.15f * MathF.Cos(_stroke * MathF.Tau);
            return Matrix4x4.CreateTranslation(0, Body.Shape.LegLength, 0)
                * Matrix4x4.CreateRotationX(lean)
                * Matrix4x4.CreateScale(Size)
                * Matrix4x4.CreateTranslation(Feet);
        }
    }

    /// <summary>
    /// The hands make a flat circle. Pushing forward they are a little higher, which puts the blade deep into the
    /// water; on the way back they are lower, and the blade comes up. The oar turns around the oarlock, so everything
    /// that the hands do, the blade does the other way around.
    /// </summary>
    Vector3 Hands
    {
        get
        {
            float angle = _stroke * MathF.Tau;
            var rest = Feet + new Vector3(0.02f, 1.02f, 0.80f);
            return rest + new Vector3(0, 0.12f * MathF.Sin(angle), -Reach * MathF.Cos(angle));
        }
    }

    static Vector3 AlongOar(Vector3 hands) => Vector3.Normalize(Gondola.Oarlock - hands);

    /// <summary>Where the blade is, for the rings that it makes.</summary>
    public Vector3 Blade => Hands + AlongOar(Hands) * (OarLength - 0.6f);

    // ---- Drawing ------------------------------------------------------------------------------------------

    public void Draw(Renderer renderer, Matrix4x4 boat)
    {
        var place = Placement * boat;
        renderer.DrawBird(Body, place, pose: new Vector4(0, 0, _headYaw, 0), wingRig: default);
        renderer.Draw(_jumper ??= BuildJumper().Upload(), place);
        // The hat goes where the head goes, tipped back a little because it is a warm day.
        var onHead = Matrix4x4.CreateRotationX(-0.24f)
            * Matrix4x4.CreateRotationY(_headYaw)
            * Matrix4x4.CreateTranslation(HatPlace);
        renderer.Draw(_hat ??= StrawHat.Build().Upload(), onHead * place);
        // CreateWorld makes the matrix for "stand here and look that way". Looking is along -Z, so the oar is, too.
        var end = Hands - AlongOar(Hands) * 0.45f;
        renderer.Draw(_oar ??= BuildOar().Upload(),
            Matrix4x4.CreateWorld(end, AlongOar(Hands), Vector3.UnitY) * boat);
        _arms.Draw(renderer, boat);
    }

    static MeshBuilder BuildOar()
    {
        const float blade = 1.35f;
        var mesh = new MeshBuilder();
        mesh.Tube(default, new(0, 0, -(OarLength - blade)), 0.030f, 0.040f, 7, Ash);
        mesh.Box(new(0, 0, -(OarLength - blade / 2)), new(0.035f, 0.20f, blade), Ash * 0.95f);
        return mesh;
    }

    /// <summary>
    /// Red and white, and tight. Every stripe is a band of its own around the body, just outside the feathers, so that
    /// the borders are sharp; painted on the plumage they would be a blur (see <see cref="Plumage"/>).
    /// </summary>
    static MeshBuilder BuildJumper()
    {
        const int stripes = 9;
        const float from = -0.36f;          // on the axis of the body: the tail
        const float to = 0.19f;             // and the neck
        const float room = 1.075f;
        // The outline of the body at even steps between those two, as a share of its full girth; see BirdSkin.
        float[] girth = [0.58f, 0.75f, 0.89f, 0.97f, 1, 1, 0.98f, 0.95f];
        var shape = Body.Shape;

        Vector3 OnBody(float along, float angle)
        {
            float share = Mathematics.Sample(girth, along) * room;
            var level = new Vector3(MathF.Cos(angle) * shape.HalfWidth * share,
                MathF.Sin(angle) * shape.HalfHeight * share, float.Lerp(from, to, along));
            return shape.SitUp(level);
        }

        var mesh = new MeshBuilder();
        for (int i = 0; i < stripes; i++)
        {
            float start = i / (float)stripes;
            var color = i % 2 == 0 ? Red : White;
            mesh.AddSurface(columns: 22, rows: 2,
                (u, v) => OnBody(start + (1 - v) / stripes, u * MathF.Tau), (_, _, _) => color);
        }
        return mesh;
    }

    /// <summary>
    /// Two wings that have learned to be arms. The shoulders are on the body, the hands are on the oar, and
    /// <see cref="Mathematics.FindJoint"/> finds the elbows.
    /// </summary>
    void BuildArms(MeshBuilder mesh)
    {
        const int rings = 5;
        var place = Placement;
        var hands = Hands;
        var along = AlongOar(hands);
        foreach (int side in new[] { -1, 1 })
        {
            var onBody = Body.Shape.SitUp(new Vector3(side * Body.Shape.HalfWidth * 0.86f, 0.06f, 0.10f));
            var shoulder = Vector3.Transform(onBody, place);
            var hand = hands + along * (side < 0 ? 0.14f : -0.26f);
            var elbow = Mathematics.FindJoint(
                shoulder, hand, UpperArm, ForeArm, bendToward: new(side * 1.1f, -0.8f, -0.2f));
            for (int i = 0; i < rings; i++)
            {
                var from = Vector3.Lerp(shoulder, elbow, i / (float)rings);
                var to = Vector3.Lerp(shoulder, elbow, (i + 1f) / rings);
                mesh.Tube(from, to, 0.105f - 0.007f * i, 0.098f - 0.007f * i, 9, i % 2 == 0 ? White : Red);
            }
            mesh.Tube(elbow, hand, 0.068f, 0.045f, 8, White);
            mesh.Ball(elbow, new(0.070f, 0.070f, 0.070f), detail: 1, White);
            AddFeathers(mesh, elbow, hand);
        }
    }

    /// <summary>
    /// Whatever is left of the wing hangs below the forearm, with the black tips that make it a gull.
    /// </summary>
    static void AddFeathers(MeshBuilder mesh, Vector3 elbow, Vector3 hand)
    {
        const int feathers = 5;
        for (int i = 0; i < feathers; i++)
        {
            var start = Vector3.Lerp(elbow, hand, (i - 0.4f) / feathers);
            var end = Vector3.Lerp(elbow, hand, (i + 1.3f) / feathers);
            var tip = Vector3.Lerp(start, end, 0.3f) + new Vector3(0, -0.34f + i * 0.03f, -0.12f);
            var towardTip = 0.55f;
            var left = Vector3.Lerp(start, tip, towardTip);
            var right = Vector3.Lerp(end, tip, towardTip);
            mesh.Quad(start, end, right, left, Hex(0xA9B0B8));
            mesh.Tri(left, right, tip, Black);
        }
    }

    public void Dispose()
    {
        foreach (var mesh in new[] { _hat, _jumper, _oar })
        {
            if (mesh is { } uploaded) Raylib.UnloadMesh(uploaded);
        }
        _hat = _jumper = _oar = null;
        _arms.Dispose();
    }
}
