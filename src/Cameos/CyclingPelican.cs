using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;
using Birds3D.Species.Families;
using Raylib_cs;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// The rider and the bicycle as one: whoever tells how far it has gone gets turning wheels, turning pedals and two legs
/// that keep up with them. Where it goes is up to the story, see <see cref="PelicanCyclist"/>.
/// </summary>
sealed class CyclingPelican : IDisposable
{
    const float GearRatio = 0.42f;          // turns of the pedals per turn of the wheel
    const float ThighLength = 0.50f;
    const float ShinLength = 0.54f;
    const float TireWidth = 0.075f;         // meters

    static readonly Vector3 LegColor = Pelicans.Pelican.Plumage.Legs;
    static readonly Vector3 CrankColor = Hex(0xB9BCC2);

    /// <summary>
    /// An ordinary pelican sitting up straight, without legs or folded wings: those are busy and drawn separately.
    /// </summary>
    static readonly BirdSpecies Rider = Pelicans.Pelican with
    {
        Shape = Pelicans.Pelican.Shape with
        {
            Pitch = 42,
            LegLength = 0.05f,
            LegRadius = 0,
            WingLength = 0,
            HeadPerched = new(0.86f, 0.34f),
            NeckPerched = [new(0.34f, 0.44f), new(0.56f, 0.24f), new(0.78f, 0.20f)],
        },
    };

    static readonly MeshBuilder FrameShape = Bicycle.BuildFrame();
    static readonly MeshBuilder WheelShape = Bicycle.BuildWheel();
    static readonly MeshBuilder ArmShape = BuildArms();

    // The rear wheel follows the front wheel so closely that one line would do, but where it wobbles there are two.
    readonly RollingTrack _frontTrack = new(PrintShape.Tire, TireWidth);
    readonly RollingTrack _rearTrack = new(PrintShape.Tire, TireWidth);
    Mesh? _frame;
    Mesh? _wheel;
    Mesh? _arms;

    /// <summary>In meters. Everything that turns follows from this.</summary>
    public float Traveled { get; set; }

    /// <summary>Radians to the left; 0 watches the road.</summary>
    public float HeadYaw { get; set; }

    /// <summary>Radians, sideways. It is not very steady, and less so when it is not looking.</summary>
    float Wobble => MathF.Sin(Traveled * 1.3f) * 0.025f
        + MathF.Abs(HeadYaw) * 0.03f * MathF.Sin(Traveled * 4);

    /// <summary>From lengths on the bicycle to a place in the world, also for whatever is tied to it.</summary>
    /// <param name="at">On the ground, between the wheels.</param>
    /// <param name="yaw">The way it rides, in radians.</param>
    public Matrix4x4 Placement(Vector3 at, float yaw) => Matrix4x4.CreateRotationZ(Wobble)
        * Matrix4x4.CreateRotationY(yaw)
        * Matrix4x4.CreateTranslation(at);

    public void LeaveTracks(Stage stage, Vector3 at, float yaw)
    {
        // It is hardly ever quite upright, and steers a little to the side to which it leans.
        var aside = new Vector3(Wobble * 1.6f, 0, 0);
        var place = Placement(at, yaw);
        _frontTrack.RollTo(stage, Vector3.Transform(Bicycle.FrontHub with { Y = 0 } + aside, place));
        _rearTrack.RollTo(stage, Vector3.Transform(Bicycle.RearHub with { Y = 0 }, place));
    }

    public void Draw(Renderer renderer, Vector3 at, float yaw)
    {
        var place = Placement(at, yaw);
        float wheelAngle = Traveled / Bicycle.WheelRadius;
        float crankAngle = wheelAngle * GearRatio;
        // The body bobs with the pedaling.
        var body = new Vector3(0, 1.38f + 0.012f * MathF.Sin(crankAngle * 2), -0.20f);

        DrawBicycle(renderer, place, wheelAngle);
        renderer.DrawBird(Rider,
            Matrix4x4.CreateScale(Rider.Scale) * Matrix4x4.CreateTranslation(body) * place,
            pose: new Vector4(0, 0, HeadYaw, 0),
            wingRig: default);
        renderer.Draw(_arms ??= ArmShape.Upload(), place);
        DrawLeg(renderer, place, body, side: -1, crankAngle + MathF.PI);
        DrawLeg(renderer, place, body, side: 1, crankAngle);
    }

    void DrawBicycle(Renderer renderer, Matrix4x4 place, float wheelAngle)
    {
        renderer.Draw(_frame ??= FrameShape.Upload(), place);
        var wheel = _wheel ??= WheelShape.Upload();
        var turn = Matrix4x4.CreateRotationX(wheelAngle);
        // Left to right: turn around its own axle, move to the hub, then go wherever the bicycle goes.
        renderer.Draw(wheel, turn * Matrix4x4.CreateTranslation(Bicycle.RearHub) * place);
        renderer.Draw(wheel, turn * Matrix4x4.CreateTranslation(Bicycle.FrontHub) * place);
    }

    /// <summary>One crank with its pedal, and the leg that pushes it.</summary>
    static void DrawLeg(Renderer renderer, Matrix4x4 place, Vector3 body, int side, float crankAngle)
    {
        Vector3 ToWorld(Vector3 onBicycle) => Vector3.Transform(onBicycle, place);

        var axleEnd = Bicycle.PedalAxle + new Vector3(side * 0.07f, 0, 0);
        var crank = new Vector3(0, MathF.Cos(crankAngle), MathF.Sin(crankAngle)) * Bicycle.CrankLength;
        var pedal = axleEnd + crank;
        renderer.DrawRod(ToWorld(axleEnd), ToWorld(pedal), 0.016f, CrankColor);
        renderer.DrawRod(ToWorld(pedal), ToWorld(pedal + new Vector3(side * 0.15f, 0, 0)), 0.022f, Hex(0x2A2A2C));

        var hip = body + new Vector3(side * 0.13f, -0.24f, 0.02f);
        var foot = pedal + new Vector3(side * 0.08f, 0.03f, 0);
        var knee = Mathematics.FindJoint(hip, foot, ThighLength, ShinLength, bendToward: Vector3.UnitZ);
        renderer.DrawRod(ToWorld(hip), ToWorld(knee), 0.042f, LegColor);
        renderer.DrawRod(ToWorld(knee), ToWorld(foot), 0.030f, LegColor);

        var tint = new Vector4(LegColor, 1);
        renderer.DrawBall(Matrix4x4.CreateScale(0.046f) * Matrix4x4.CreateTranslation(knee) * place, tint);
        float footTilt = 0.12f * MathF.Sin(crankAngle);
        var footPlace = Matrix4x4.CreateScale(0.085f, 0.022f, 0.15f)
            * Matrix4x4.CreateRotationX(footTilt)
            * Matrix4x4.CreateTranslation(foot + new Vector3(0, 0, 0.06f));
        renderer.DrawBall(footPlace * place, tint);
    }

    /// <summary>Wings held forward to the handlebars, black flight feathers hanging below.</summary>
    static MeshBuilder BuildArms()
    {
        const int feathers = 5;
        var mesh = new MeshBuilder();
        var white = Hex(0xF8F5EE);
        var black = Hex(0x26252A);
        foreach (int side in new[] { -1, 1 })
        {
            var shoulder = new Vector3(side * 0.15f, 1.60f, -0.10f);        // hidden inside the body
            var upperArm = new Vector3(side * 0.27f, 1.50f, -0.02f);
            var elbow = new Vector3(side * 0.35f, 1.31f, 0.02f);
            var hand = new Vector3(side * (Bicycle.Grip.X + 0.01f), Bicycle.Grip.Y + 0.02f, Bicycle.Grip.Z - 0.05f);
            mesh.Hose([shoulder, upperArm, elbow, hand], [0.07f, 0.11f, 0.075f, 0.034f], sides: 10, white);
            for (int i = 0; i < feathers; i++)
            {
                // Each feather is wider than its share of the arm, so together they close.
                var start = Vector3.Lerp(elbow, hand, (i - 0.6f) / feathers);
                var end = Vector3.Lerp(elbow, hand, (i + 1.4f) / feathers);
                var hang = new Vector3(side * 0.02f, -0.24f + i * 0.015f, -0.13f);
                var tip = Vector3.Lerp(start, end, 0.4f) + hang;
                mesh.Tri(start, end, tip, black);
                // Shorter white ones on top.
                var outward = new Vector3(side * 0.012f, 0, 0);
                mesh.Tri(start + outward, end + outward, Vector3.Lerp(start, tip, 0.55f) + outward, white);
            }
        }
        return mesh;
    }

    public void Dispose()
    {
        if (_frame is { } frame) Raylib.UnloadMesh(frame);
        if (_wheel is { } wheel) Raylib.UnloadMesh(wheel);
        if (_arms is { } arms) Raylib.UnloadMesh(arms);
        _frame = null;
        _wheel = null;
        _arms = null;
    }
}
