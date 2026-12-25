using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Penguins;

/// <summary>
/// A penguin as a puppet. Nothing on it bends; it is a handful of stiff pieces that turn around their joints, and that
/// is about how a penguin works. The trick is in the order of the matrices. A flipper is first turned about its own
/// shoulder, then put where the shoulder is on the body, and then it goes wherever the body goes. So whoever moves the
/// body moves everything, and nobody has to know where in the world a shoulder is.
/// </summary>
public sealed class Penguin
{
    public const float Height = 0.80f;      // meters; a tall one, but there are such Adélies
    const float StepLength = 0.11f;         // meters
    const float WaddleAngle = 0.16f;        // radians to either side
    const int ScarfPieces = 4;

    readonly Stage _stage;
    readonly float _size;
    readonly Movable _torso;
    readonly Movable _head;
    readonly Movable[] _flippers;
    readonly Movable[] _feet;
    readonly Movable? _goggles;
    readonly Movable? _scarf;
    readonly Movable[] _scarfEnd = [];
    readonly Feet _tracks = new(count: 2);
    float _time;
    float _steps;
    float _stepsBefore;                     // at the last Update, to see whether it is walking
    float _walkShare;
    float _headYaw;
    float _headPitch;
    float _raise;
    float _gogglesDown;

    // ---- What a script sets. Angles in radians ------------------------------------------------------------

    /// <summary>The point between its feet, when it stands.</summary>
    public Vector3 Feet { get; set; }
    public float Yaw { get; set; }
    public float YawGoal { get; set; }

    /// <summary>Forward, about its feet.</summary>
    public float Lean { get; set; }

    /// <summary>Forward, about its middle: 0 is upright, a quarter turn is flat on its belly in the air.</summary>
    public float Flight { get; set; }

    /// <summary>About its own long axis, as in a turn in the air.</summary>
    public float Roll { get; set; }

    /// <summary>How far it is pressed together, 0..1, before a jump and after a landing.</summary>
    public float Squash { get; set; }

    public float HeadYawGoal { get; set; }
    public float HeadPitchGoal { get; set; }

    /// <summary>How far the flippers are lifted: 0 hangs down, a quarter turn is straight out.</summary>
    public float RaiseGoal { get; set; } = 0.14f;

    /// <summary>Beats per second and the width of each beat; 0 keeps them still.</summary>
    public float FlapRate { get; set; }
    public float FlapWidth { get; set; }

    /// <summary>0 has the feet on the ground, 1 stretches them out behind.</summary>
    public float FeetBack { get; set; }

    /// <summary>For a pilot: 1 has them on the eyes, 0 on the forehead.</summary>
    public float GogglesGoal { get; set; }

    /// <summary>How hard the air pulls at the scarf, 0..1, and whether it pulls it up, as in a fall.</summary>
    public float Wind { get; set; }
    public bool IsFalling { get; set; }

    public bool IsPilot => _goggles != null;
    public Vector3 Middle => Feet + new Vector3(0, 0.5f * _size, 0);

    public Penguin(Stage stage, Vector3 feet, float yaw, float size, bool isPilot)
    {
        _stage = stage;
        _size = Height * size;
        Feet = feet;
        Yaw = YawGoal = yaw;
        _torso = Add(PenguinBody.BuildTorso());
        _head = Add(PenguinBody.BuildHead());
        _flippers = [Add(PenguinBody.BuildFlipper(-1)), Add(PenguinBody.BuildFlipper(1))];
        _feet = [Add(PenguinBody.BuildFoot()), Add(PenguinBody.BuildFoot())];
        if (isPilot)
        {
            _goggles = Add(PenguinBody.BuildGoggles());
            _scarf = Add(PenguinBody.BuildScarf());
            _scarfEnd = [.. Enumerable.Range(1, ScarfPieces)
                .Select(i => Add(PenguinBody.BuildScarfPiece(isLast: i == ScarfPieces)))];
        }
        Arrange();
    }

    Movable Add(MeshBuilder mesh)
    {
        var part = new Movable(mesh, Matrix4x4.Identity);
        _stage.Movables.Add(part);
        return part;
    }

    // ---- Movement -----------------------------------------------------------------------------------------

    public void LookAt(Vector3 point)
    {
        var line = point - (Feet + new Vector3(0, 0.85f * _size, 0));
        float yaw = MathF.IEEERemainder(MathF.Atan2(line.X, line.Z) - Yaw, MathF.Tau);
        HeadYawGoal = Math.Clamp(yaw, -1.5f, 1.5f);
        float up = MathF.Atan2(line.Y, new Vector2(line.X, line.Z).Length());
        HeadPitchGoal = Math.Clamp(-up, -0.8f, 0.6f);
    }

    public void LookAhead() => HeadYawGoal = HeadPitchGoal = 0;

    /// <summary>Turns toward a point in the plane, and waddles there. True when it has arrived.</summary>
    /// <param name="speed">In meters per second.</param>
    public bool WalkTo(Vector2 goal, float speed, float dt)
    {
        var way = goal - new Vector2(Feet.X, Feet.Z);
        float left = way.Length();
        if (left < 0.05f)
        {
            _walkShare = EaseToward(_walkShare, 0, rate: 10, dt);
            return true;
        }
        YawGoal = MathF.Atan2(way.X, way.Y);
        // It walks only as far as it is facing the right way.
        float facing = MathF.Max(MathF.Cos(YawGoal - Yaw), 0);
        float distance = MathF.Min(speed * facing * facing * dt, left);
        var place = new Vector2(Feet.X, Feet.Z) + way / left * distance;
        Feet = _stage.OnGround(place.X, place.Y);
        Waddle(distance, dt);
        return false;
    }

    /// <summary>
    /// The feet follow from the distance, so they never slide. With legs this short, every step means shifting the
    /// whole penguin over the other foot.
    /// </summary>
    public void Waddle(float distance, float dt)
    {
        _steps += distance / StepLength;
        _walkShare = EaseToward(_walkShare, 1, rate: 10, dt);
    }

    public void Update(float dt)
    {
        _time += dt;
        Yaw += MathF.IEEERemainder(YawGoal - Yaw, MathF.Tau) * (1 - MathF.Exp(-6 * dt));
        _headYaw = EaseToward(_headYaw, HeadYawGoal, rate: 9, dt);
        _headPitch = EaseToward(_headPitch, HeadPitchGoal, rate: 9, dt);
        _raise = EaseToward(_raise, RaiseGoal, rate: 10, dt);
        _gogglesDown = EaseToward(_gogglesDown, GogglesGoal, rate: 16, dt);
        if (_steps == _stepsBefore) _walkShare = EaseToward(_walkShare, 0, rate: 10, dt);
        _stepsBefore = _steps;
        Arrange();
        LeaveTracks();
    }

    void LeaveTracks()
    {
        const float footLength = 0.15f;             // in penguins
        if (FeetBack > 0.3f)
        {
            _tracks.LiftAll();
            return;
        }
        _tracks.StandAt(_stage, Feet);
        for (int i = 0; i < 2; i++)
        {
            var sole = Vector3.Transform(new Vector3(0, -PenguinBody.Ankle.Y, 0.04f), _feet[i].Place);
            _tracks.Put(_stage, i, sole, Yaw, PrintShape.Webbed, footLength * _size);
        }
    }

    // ---- Putting the pieces together ----------------------------------------------------------------------

    void Arrange()
    {
        float step = _steps * MathF.PI;
        var root = Matrix4x4.CreateScale(1 + 0.45f * Squash, 1 - 0.7f * Squash, 1 + 0.45f * Squash)
            * Matrix4x4.CreateRotationY(Roll)
            * About(new(0, 0.45f, 0), Matrix4x4.CreateRotationX(Flight))
            * Matrix4x4.CreateRotationZ(WaddleAngle * _walkShare * MathF.Sin(step))
            * Matrix4x4.CreateRotationX(Lean)
            * Matrix4x4.CreateScale(_size)
            * Matrix4x4.CreateRotationY(Yaw)
            * Matrix4x4.CreateTranslation(Feet);
        _torso.Place = root;

        var head = Matrix4x4.CreateRotationX(_headPitch) * Matrix4x4.CreateRotationY(_headYaw)
            * Matrix4x4.CreateTranslation(PenguinBody.Neck) * root;
        _head.Place = head;
        for (int i = 0; i < 2; i++)
        {
            int side = i * 2 - 1;
            _flippers[i].Place = Flipper(side) * root;
            _feet[i].Place = Foot(side, step) * root;
        }
        if (_goggles != null) _goggles.Place = Goggles() * head;
        if (_scarf != null) _scarf.Place = root;
        ArrangeScarf(root);
    }

    Matrix4x4 Flipper(int side)
    {
        float raise = _raise + FlapWidth * MathF.Sin(_time * FlapRate * MathF.Tau);
        // Hanging down, a flipper lies flat against the body. Held out, its broad side turns to the front.
        float twist = 1.25f * SmoothStep(0.2f, 1.1f, _raise);
        return Matrix4x4.CreateRotationY(side * twist)
            * Matrix4x4.CreateRotationZ(side * raise)
            * Matrix4x4.CreateTranslation(PenguinBody.Shoulder * new Vector3(side, 1, 1));
    }

    Matrix4x4 Foot(int side, float step)
    {
        float swing = MathF.Sin(step + (side > 0 ? 0 : MathF.PI));      // above 0 this foot is in the air
        var stepped = new Vector3(0, 0.05f * MathF.Max(swing, 0), 0.06f * MathF.Cos(step + (side > 0 ? MathF.PI : 0)));
        float ankle = float.Lerp(-Lean, 1.7f, FeetBack);
        return Matrix4x4.CreateRotationX(ankle)
            * Matrix4x4.CreateTranslation(PenguinBody.Ankle * new Vector3(side, 1, 1) + stepped * _walkShare);
    }

    /// <summary>They slide up over the forehead, around the middle of the head.</summary>
    Matrix4x4 Goggles() => About(PenguinBody.MiddleOfHead, Matrix4x4.CreateRotationX(-0.85f * (1 - _gogglesDown)));

    /// <summary>
    /// A chain, like the tail of a fox: every piece hangs from the end of the one before, and is a little later with
    /// everything. That is all it takes to look like cloth in the wind.
    /// </summary>
    void ArrangeScarf(Matrix4x4 root)
    {
        var joint = Matrix4x4.CreateTranslation(0.03f, 0.735f, -0.115f) * root;
        for (int i = 0; i < _scarfEnd.Length; i++)
        {
            float flutter = (0.05f + 0.42f * Wind) * MathF.Sin(_time * (2 + 11 * Wind) - i * 1.1f);
            float hang = i == 0 ? (IsFalling ? 2.7f : 0.30f + 0.35f * Wind) : 0;
            _scarfEnd[i].Place = Matrix4x4.CreateRotationX(hang + flutter) * joint;
            joint = Matrix4x4.CreateTranslation(0, -PenguinBody.ScarfPiece, 0) * _scarfEnd[i].Place;
        }
    }

    /// <summary>
    /// Matrices turn around the origin. To turn around another point, bring that point to the origin first, and back
    /// afterward.
    /// </summary>
    static Matrix4x4 About(Vector3 point, Matrix4x4 turn) =>
        Matrix4x4.CreateTranslation(-point) * turn * Matrix4x4.CreateTranslation(point);
}
