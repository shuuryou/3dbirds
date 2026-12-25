using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Saucer;

/// <summary>
/// The pilot. It could not sleep, it was thirsty, and it did not expect to meet anybody at this hour: hence the
/// dressing gown and the slippers. Faces +Z in its own measure, stands on the origin, and its left hand is at +X.
/// </summary>
public sealed class Visitor : IDisposable
{
    public const float Size = 1.18f;            // meters per unit; it is 1.6 units tall, without the feelers
    const float StepLength = 0.30f;             // units
    const float UpperArm = 0.24f;
    const float Forearm = 0.24f;
    const float WaistHeight = 0.66f;

    static readonly Vector3 Skin = Hex(0x7DB84E);
    static readonly Vector3 Gown = Hex(0x8E2338);
    static readonly Vector3 GownCheck = Hex(0x5E1830);
    static readonly Vector3 Cream = Hex(0xEBDCB8);
    static readonly Vector3 Slipper = Hex(0xF0B93A);
    static readonly Vector3 EyeBlack = Hex(0x0B0A12);

    readonly FlexibleMesh _mesh = new();
    float _time;
    float _walkShare;
    float _stepPhase;                           // in steps
    float _feelerSwing;                         // radians; they lag behind the head like fishing rods
    float _feelerSpeed;
    float _lastHeadYaw;
    float _blinkIn = 2;
    readonly Feet _feet = new(count: 2);

    public Vector3 Spot { get; set; }           // on the ground, or wherever its feet are
    public float Yaw { get; set; }
    public float YawGoal { get; set; }

    // What it is doing; everything slides toward these.
    public Vector3? LookAt { get; set; }

    /// <summary>In the world, for the right hand. Without it the arm hangs, or swings along.</summary>
    public Vector3? Reach { get; set; }
    public float LeanGoal { get; set; }         // radians forward
    public float HeadRollGoal { get; set; }

    /// <summary>0 has no opinion, 1 smiles.</summary>
    public float SmileGoal { get; set; }

    /// <summary>The right foot: 0 stands, below zero it swings back, 1 is as far forward and up as it goes.</summary>
    public float Kick { get; set; }

    float _lean;
    float _headYaw;
    float _headPitch;
    float _headRoll;
    float _smile;
    Vector3 _rightHand = new(-0.27f, 0.52f, 0.05f);

    public Matrix4x4 Placement => Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationY(Yaw)
        * Matrix4x4.CreateTranslation(Spot);
    public Vector3 HeadPosition => Vector3.Transform(new Vector3(0, 1.3f, 0), Placement);
    public Vector3 RightHand => Vector3.Transform(_rightHand, Placement);

    // ---- Movement -----------------------------------------------------------------------------------------

    /// <summary>Shuffles in a straight line. The feet follow from the distance, so they never slide.</summary>
    public Beat WalkTo(Vector3 place, float speed)
    {
        float now = 0;
        return dt =>
        {
            var way = (place - Spot) with { Y = 0 };
            float left = way.Length();
            if (left < 0.03f)
            {
                _walkShare = 0;
                return true;
            }
            YawGoal = MathF.Atan2(way.X, way.Z);
            float turned = MathF.Max(MathF.Cos(YawGoal - Yaw), 0);
            now = EaseToward(now, speed * MathF.Min(1, left * 2.5f + 0.15f) * turned, rate: 6, dt);
            float distance = MathF.Min(now * dt, left);
            Spot += way / left * distance;
            _stepPhase += distance / (StepLength * Size);
            _walkShare = EaseToward(_walkShare, 1, rate: 8, dt);
            return false;
        };
    }

    public Beat TurnTo(float yaw, float seconds) => dt =>
    {
        YawGoal = yaw;
        return (seconds -= dt) <= 0;
    };

    /// <summary>Now, and not only when it happens to be time.</summary>
    public void Blink() => _blinkIn = 0;

    public void Update(float dt)
    {
        _time += dt;
        // The short way around, also when that leads past half a turn.
        Yaw += MathF.IEEERemainder(YawGoal - Yaw, MathF.Tau) * (1 - MathF.Exp(-6 * dt));
        _lean = EaseToward(_lean, LeanGoal, rate: 6, dt);
        _headRoll = EaseToward(_headRoll, HeadRollGoal, rate: 6, dt);
        _smile = EaseToward(_smile, SmileGoal, rate: 7, dt);
        TurnHead(dt);
        SwingFeelers(dt);
        MoveRightHand(dt);
        _blinkIn -= dt;
        if (_blinkIn < -0.13f) _blinkIn = 1.6f + 2.2f * MathF.Abs(MathF.Sin(_time * 7.3f));
        _mesh.Reshape(Build);
    }

    /// <summary>Call after Update, when it is out of doors. No other planet has such footprints: they are slippers.
    /// </summary>
    public void LeaveTracks(Stage stage)
    {
        const float slipperLength = 0.30f;                      // units
        var fromAnkleToSole = new Vector3(0, -0.055f, 0.05f);
        _feet.StandAt(stage, Spot);
        for (int foot = 0; foot < 2; foot++)
        {
            var sole = Vector3.Transform(Foot(foot * 2 - 1) + fromAnkleToSole, Placement);
            _feet.Put(stage, foot, sole, Yaw, PrintShape.Slipper, slipperLength * Size);
        }
    }

    void TurnHead(float dt)
    {
        float yaw = 0;
        float pitch = 0;
        if (LookAt is { } point)
        {
            var line = point - HeadPosition;
            yaw = Math.Clamp(MathF.IEEERemainder(MathF.Atan2(line.X, line.Z) - Yaw, MathF.Tau), -1.5f, 1.5f);
            pitch = Math.Clamp(-MathF.Atan2(line.Y, new Vector2(line.X, line.Z).Length()), -0.6f, 0.6f);
        }
        _headYaw = EaseToward(_headYaw, yaw, rate: 6, dt);
        _headPitch = EaseToward(_headPitch, pitch, rate: 6, dt);
    }

    /// <summary>A pendulum on a spring: pulled back to the middle, slowed down a little, and pushed by the
    /// head.</summary>
    void SwingFeelers(float dt)
    {
        const float stiffness = 130;
        const float friction = 5;
        float headTurn = (_headYaw + Yaw - _lastHeadYaw) / dt;
        _lastHeadYaw = _headYaw + Yaw;
        float push = Math.Clamp(-headTurn * 6, -40, 40) + _walkShare * 9 * MathF.Sin(_stepPhase * MathF.Tau);
        _feelerSpeed += (push - stiffness * _feelerSwing - friction * _feelerSpeed) * MathF.Min(dt, 1 / 30f);
        _feelerSwing += _feelerSpeed * MathF.Min(dt, 1 / 30f);
    }

    void MoveRightHand(float dt)
    {
        var goal = new Vector3(-0.29f, 0.50f, 0.04f + 0.13f * _walkShare * MathF.Sin(_stepPhase * MathF.PI));
        if (Reach is { } point && Matrix4x4.Invert(Placement, out var toLocal)) goal = Vector3.Transform(point,
            toLocal);
        _rightHand += (goal - _rightHand) * (1 - MathF.Exp(-8 * dt));
    }

    // ---- Shape --------------------------------------------------------------------------------------------

    void Build(MeshBuilder mesh)
    {
        // the weight goes over the standing foot
        float sway = 0.03f * _walkShare * MathF.Sin(_stepPhase * MathF.PI);
        float bob = 0.018f * _walkShare * MathF.Abs(MathF.Cos(_stepPhase * MathF.PI));
        AddLeg(mesh, side: 1, Foot(1));
        AddLeg(mesh, side: -1, Foot(-1));

        // Everything above the hips leans together.
        var hips = new Vector3(0, 0.5f, 0);
        var body = Matrix4x4.CreateTranslation(-hips) * Matrix4x4.CreateRotationX(_lean)
            * Matrix4x4.CreateRotationZ(-sway)
            * Matrix4x4.CreateTranslation(hips + new Vector3(sway, bob, 0));
        mesh.At(body, () =>
        {
            AddGown(mesh);
            // One hand is in the pocket. It is that kind of evening.
            AddArm(mesh, side: 1, new Vector3(0.245f, 0.55f, 0.13f));
            if (Matrix4x4.Invert(body, out var toBody)) AddArm(mesh, side: -1, Vector3.Transform(_rightHand, toBody));
            var neck = new Vector3(0, 1.03f, 0);
            var turn = Matrix4x4.CreateTranslation(-neck)
                * Matrix4x4.CreateRotationX(_headPitch - _lean * 0.6f)
                * Matrix4x4.CreateRotationZ(_headRoll)
                * Matrix4x4.CreateRotationY(_headYaw)
                * Matrix4x4.CreateTranslation(neck);
            mesh.At(turn, () => AddHead(mesh));
        });
    }

    /// <summary>One step on the ground, sliding back under the body, and one through the air.</summary>
    Vector3 Foot(int side)
    {
        float round = (_stepPhase + (side > 0 ? 0 : 1)) % 2;
        float ahead = round < 1 ? 0.5f - round : round - 1.5f;
        float lifted = round < 1 ? 0 : MathF.Sin((round - 1) * MathF.PI);
        var foot = new Vector3(side * 0.105f, 0.055f + 0.07f * lifted * _walkShare, ahead * StepLength * _walkShare);
        if (side < 0) foot += new Vector3(0, 0.17f * MathF.Abs(Kick), 0.42f * Kick);
        return foot;
    }

    static void AddLeg(MeshBuilder mesh, int side, Vector3 foot)
    {
        var knee = new Vector3(side * 0.09f, 0.42f, foot.Z * 0.5f + 0.02f);
        mesh.AddLoft([knee, Vector3.Lerp(knee, foot, 0.5f), foot + new Vector3(0, 0.03f, -0.03f)],
            [new(0.045f), new(0.038f), new(0.036f)], sides: 8, Vector3.UnitX, (_, _) => Skin);
        mesh.Ball(foot + new Vector3(0, 0, 0.05f), new(0.085f, 0.060f, 0.145f), detail: 2, Slipper);
        // The pompon is what makes a slipper of it.
        mesh.Ball(foot + new Vector3(0, 0.06f, 0.11f), new(0.045f), detail: 1, Cream);
    }

    void AddGown(MeshBuilder mesh)
    {
        // The hem swings behind the hips.
        float swing = 0.04f * _walkShare * MathF.Sin(_stepPhase * MathF.PI - 0.8f);
        // A kick takes the cloth along, or the knee would come through it.
        float forward = (Kick < 0 ? 0.24f : 0.10f) * Kick;
        Vector3[] spine = [new(swing, 0.17f, forward), new(swing * 0.4f, 0.42f, forward * 0.4f), new(0, WaistHeight, 0),
            new(0, 0.86f, 0), new(0, 0.99f, 0), new(0, 1.05f, 0)];
        Vector2[] radii = [new(0.275f, 0.245f), new(0.225f, 0.195f), new(0.165f, 0.140f), new(0.195f, 0.140f),
            new(0.135f, 0.105f), new(0.070f, 0.070f)];
        // On this loft "up" is the back: -1 is the front, where the two sides overlap and the lining shows.
        mesh.AddLoft(spine, radii, sides: 28, Vector3.UnitX, (along, up) =>
        {
            bool isLapel = up < -0.93f + 0.35f * SmoothStep(0.55f, 0.95f, along);
            bool isHem = along < 0.05f;
            bool isCheck = (along * 9 % 1 < 0.5f) != (MathF.Asin(Math.Clamp(up, -1, 1))
                * 2.6f % 1 is > -0.5f and < 0.5f);
            return isLapel || isHem ? Cream : isCheck ? GownCheck : Gown;
        });
        mesh.AddLoft([new(0, WaistHeight - 0.035f, 0), new(0, WaistHeight + 0.035f, 0)],
            [new(0.182f, 0.157f), new(0.182f, 0.157f)],
            sides: 18, Vector3.UnitX, (_, _) => Cream);
        foreach (int end in new[] { -1, 1 })
            mesh.Tube(new(end * 0.02f, WaistHeight, 0.16f), new(end * 0.045f + swing, WaistHeight - 0.20f, 0.20f),
                0.016f, 0.022f, 5,
                Cream);
    }

    static void AddArm(MeshBuilder mesh, int side, Vector3 hand)
    {
        var shoulder = new Vector3(side * 0.165f, 0.92f, 0);
        var way = hand - shoulder;
        const float longest = UpperArm + Forearm - 0.01f;
        if (way.Length() > longest) hand = shoulder + Vector3.Normalize(way) * longest;
        var elbow = FindJoint(shoulder, hand, UpperArm, Forearm, new Vector3(side * 0.7f, -0.3f, -0.8f));
        var wrist = Vector3.Lerp(elbow, hand, 0.80f);
        mesh.AddLoft([shoulder, elbow, wrist], [new(0.070f), new(0.066f), new(0.085f)], sides: 10, Vector3.UnitX,
            (along, _) => along > 0.88f ? Cream : Gown);
        mesh.Ball(hand, new(0.045f), detail: 1, Skin);
        var along = Vector3.Normalize(hand - elbow);
        for (int finger = -1; finger <= 1; finger++)
        {
            var tip = hand + along * 0.075f + new Vector3(finger * 0.032f, finger * 0.012f, 0);
            mesh.Tube(hand, tip, 0.020f, 0.017f, 5, Skin);
        }
    }

    void AddHead(MeshBuilder mesh)
    {
        // Three quarters of it is brain, and look where that got it.
        mesh.AddLoft([new(0, 1.02f, 0.03f), new(0, 1.07f, 0.045f), new(0, 1.18f, 0.03f), new(0, 1.34f, 0),
            new(0, 1.50f, -0.02f),
                new(0, 1.60f, -0.02f), new(0, 1.625f, -0.02f)],
            [new(0.035f, 0.035f), new(0.095f, 0.090f), new(0.190f, 0.165f), new(0.285f, 0.245f), new(0.250f, 0.225f),
                new(0.125f, 0.110f), new(0.012f, 0.012f)],
            sides: 22, Vector3.UnitX, (along, up) => Mix(Skin, Skin * 0.82f, SmoothStep(0.2f, 1, up)));

        // Closed eyes lie level. Two slanting slits would look like a plan.
        float open = _blinkIn < 0 ? 0.12f : 1;
        foreach (int side in new[] { -1, 1 })
        {
            var place = Matrix4x4.CreateRotationZ(side * 0.42f * open) * Matrix4x4.CreateRotationY(side * 0.42f)
                * Matrix4x4.CreateTranslation(side * 0.122f, 1.27f, 0.185f);
            mesh.At(place, () =>
            {
                mesh.Ball(default, new(0.074f, 0.112f * open, 0.050f), detail: 2, EyeBlack);
                // Behind the lid while it blinks. Leaving it out is not possible: the mesh has to keep its triangles.
                float glint = open < 1 ? -0.05f : 0.042f;
                mesh.Glow = 0.8f;
                mesh.Ball(new(0.022f, 0.045f, glint), new(0.017f, 0.020f, 0.010f), detail: 0,
                    Vector3.One);
                mesh.Glow = 0;
            });
            AddFeeler(mesh, side);
        }
        AddMouth(mesh);
    }

    /// <summary>Mostly it has no opinion: a short straight line. A smile makes it wider, and lifts its ends.</summary>
    void AddMouth(MeshBuilder mesh)
    {
        const int pieces = 8;
        float halfWidth = 0.035f + 0.045f * _smile;
        Vector3 OnLip(int piece)
        {
            float aside = piece * 2f / pieces - 1;          // from -1 to 1
            float x = aside * halfWidth;
            float y = 1.105f + (0.036f * aside * aside - 0.012f) * _smile;
            // It follows the chin, which is round.
            return new Vector3(x, y, 0.146f - 3.2f * x * x + 0.45f * (y - 1.105f));
        }

        float thickness = 0.008f + 0.003f * _smile;
        for (int i = 0; i < pieces; i++)
            mesh.Tube(OnLip(i), OnLip(i + 1), thickness, thickness, 5, Skin * 0.40f);
    }

    void AddFeeler(MeshBuilder mesh, int side)
    {
        float bend = 0.17f * side + _feelerSwing;
        var root = new Vector3(side * 0.09f, 1.56f, 0);
        var middle = root + new Vector3(MathF.Sin(bend * 0.6f), MathF.Cos(bend * 0.6f), 0) * 0.13f;
        var tip = middle + new Vector3(MathF.Sin(bend * 1.5f), MathF.Cos(bend * 1.5f), 0.1f) * 0.13f;
        mesh.AddLoft([root, middle, tip], [new(0.016f), new(0.012f), new(0.010f)], sides: 6, Vector3.UnitZ, (_, _) =>
            Skin);
        mesh.Glow = 0.5f;
        mesh.Ball(tip, new(0.036f), detail: 1, Hex(0xE6F07A));
        mesh.Glow = 0;
    }

    public void Draw(Renderer renderer) => _mesh.Draw(renderer, Placement);

    public void Dispose() => _mesh.Dispose();
}
