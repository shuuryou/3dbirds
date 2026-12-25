using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.People;

/// <summary>
/// Somebody who walks, looks, smiles and uses their hands. A script sets goals ("look there", "this hand up"), and the
/// body gets there by itself, softly, because every value eases toward its goal. What the person looks like is in the
/// <see cref="PersonLook"/>.
/// <para>
/// There are two meshes. The body bends, so it is built again in every frame. A head does not bend, it turns, and for
/// that a matrix is enough: it is only built again when the face changes.
/// </para>
/// </summary>
public sealed class Person(PersonLook look) : IDisposable
{
    const float BuiltFor = 1.55f;           // meters; all measurements in the parts of the body are for this height
    const float StepLength = 0.40f;
    const float StepHeight = 0.055f;
    const float FurthestLook = 1.25f;       // radians to either side; an owl she is not

    readonly FlexibleMesh _bodyMesh = new();
    readonly FlexibleMesh _headMesh = new();
    readonly Feet _feet = new(count: 2);
    readonly float _size = look.Height / BuiltFor;

    Posture _posture;
    Expression _expression = new(0.5f, 0, 0);
    Expression _builtExpression = new(-1, 0, 0);
    float _hatSquash;
    float _builtSquash;
    float _time;
    float _steps;                           // how many so far; 2.5 is in the middle of the third
    float _walkShare;                       // 0 stands, 1 walks
    float _bagSpeed;
    float _speed;                           // meters per second
    float _blinkIn = 2;                     // seconds

    // ---- What the script decides --------------------------------------------------------------------------

    /// <summary>On the ground, between the feet.</summary>
    public Vector3 Spot { get; set; }

    /// <summary>Radians; 0 is toward the viewer.</summary>
    public float Yaw { get; set; }
    public float YawGoal { get; set; }

    /// <summary>A place in the world for the eyes to rest on, or null to look straight ahead.</summary>
    public Vector3? LookAt { get; set; }

    /// <summary>
    /// Where a hand should be, in the coordinates of the <see cref="Posture"/>. Null lets it hang and swing along.
    /// </summary>
    public Vector3? LeftHandGoal { get; set; }
    public Vector3? RightHandGoal { get; set; }

    public float LeanGoal { get; set; }     // radians forward
    public float SquatGoal { get; set; }    // meters down
    public float HeadRollGoal { get; set; } // radians toward the left shoulder
    public float SmileGoal { get; set; } = 0.5f;

    /// <summary>1 shuts the eyes, as one does when one is pleased.</summary>
    public float EyesClosedGoal { get; set; }

    /// <summary>1 looks up without moving the head.</summary>
    public float EyesUpGoal { get; set; }

    /// <summary>1 while somebody sits on the hat.</summary>
    public float HatSquashGoal { get; set; }

    /// <summary>Which hand carries the shopping: 1 the left, -1 the right, 0 none. Change it out of sight only.
    /// </summary>
    public int BagSide { get; set; }

    // ---- Where things are ---------------------------------------------------------------------------------

    public Matrix4x4 Placement => Matrix4x4.CreateScale(_size)
        * Matrix4x4.CreateRotationY(Yaw)
        * Matrix4x4.CreateTranslation(Spot);

    Matrix4x4 HeadPlacement => _posture.Head(PersonHead.Middle) * Placement;

    public Vector3 HeadPosition => HeadPlacement.Translation;

    /// <summary>For whoever would like to sit there.</summary>
    public Vector3 TopOfHat => Vector3.Transform(FeltHat.Top(_hatSquash), HeadPlacement);

    /// <param name="side">1 is the left, -1 the right.</param>
    public Vector3 HandPosition(int side) => Vector3.Transform(_posture.Hand(side), _posture.Sway * Placement);

    /// <summary>Turns a place in the world into one that a hand can be sent to.</summary>
    public Vector3 FromWorld(Vector3 place) =>
        Matrix4x4.Invert(Placement, out var toPerson) ? Vector3.Transform(place, toPerson) : place;

    /// <summary>
    /// Bends until a hand can get down to a height, and not further. For something at the height of her knees her back
    /// does most of it; for something on the ground the knees have to help.
    /// </summary>
    /// <param name="height">Meters above the ground.</param>
    public void BendDownTo(float height)
    {
        float low = SmoothStep(0.80f, 0.08f, height / _size);
        LeanGoal = 1.15f * MathF.Sqrt(low);
        SquatGoal = 0.26f * low;
    }

    public void StandUp() => LeanGoal = SquatGoal = 0;

    public void SetHand(int side, Vector3? goal)
    {
        if (side > 0) LeftHandGoal = goal;
        else RightHandGoal = goal;
    }

    // ---- Walking ------------------------------------------------------------------------------------------

    /// <summary>Walks in a straight line. The feet follow from the distance, so they never slide.</summary>
    public Beat WalkTo(Vector3 place, float speed) => dt =>
    {
        var way = (place - Spot) with { Y = 0 };
        float left = way.Length();
        if (left < 0.03f)
        {
            _speed = 0;
            return true;
        }
        YawGoal = MathF.Atan2(way.X, way.Z);
        // Turns first, and walks only as far as she is facing the right way. The last meter goes slower.
        float facing = MathF.Max(MathF.Cos(YawGoal - Yaw), 0);
        float wanted = speed * facing * MathF.Min(1, 0.12f + left * 1.3f);
        _speed = EaseToward(_speed, wanted, rate: 4, dt);
        float distance = MathF.Min(_speed * dt, left);
        Spot += way / left * distance;
        _steps += distance / (StepLength * _size);
        return false;
    };

    // ---- Every frame --------------------------------------------------------------------------------------

    public void Update(float dt)
    {
        _time += dt;
        // The short way around, also when that leads past half a turn.
        Yaw += MathF.IEEERemainder(YawGoal - Yaw, MathF.Tau) * (1 - MathF.Exp(-4.5f * dt));
        float oldShare = _walkShare;
        _walkShare = EaseToward(_walkShare, _speed > 0.08f ? 1 : 0, rate: 7, dt);
        _hatSquash = EaseToward(_hatSquash, HatSquashGoal, rate: 11, dt);
        MoveFace(dt);
        MoveBody(dt);
        SwingBag(push: (_walkShare - oldShare) * -1.6f, dt);

        _bodyMesh.Reshape(mesh => PersonBody.Build(mesh, look, _posture));
        if (HasFaceChanged())
        {
            _headMesh.Reshape(mesh => PersonHead.Build(mesh, look, _expression, _hatSquash));
            (_builtExpression, _builtSquash) = (_expression, _hatSquash);
        }
    }

    /// <summary>Differences that nobody can see are not worth a new head.</summary>
    bool HasFaceChanged()
    {
        const float visible = 0.004f;
        return MathF.Abs(_expression.Smile - _builtExpression.Smile) > visible
            || MathF.Abs(_expression.EyesClosed - _builtExpression.EyesClosed) > visible
            || MathF.Abs(_expression.EyesUp - _builtExpression.EyesUp) > visible
            || MathF.Abs(_hatSquash - _builtSquash) > visible;
    }

    void MoveFace(float dt)
    {
        const float blinkSeconds = 0.14f;
        _blinkIn -= dt;
        if (_blinkIn < -blinkSeconds) _blinkIn = 2.2f + 2.4f * MathF.Abs(MathF.Sin(_time * 7.3f));
        float shut = _blinkIn < 0 ? 1 : EyesClosedGoal;
        _expression = new Expression(
            EaseToward(_expression.Smile, SmileGoal, rate: 5, dt),
            EaseToward(_expression.EyesClosed, shut, _blinkIn < 0 ? 40 : 14, dt),
            EaseToward(_expression.EyesUp, EyesUpGoal, rate: 10, dt));
    }

    void MoveBody(float dt)
    {
        float breath = 0.004f * MathF.Sin(_time * 1.7f);
        float lean = EaseToward(_posture.Lean, LeanGoal + 0.05f * _walkShare, rate: 4.5f, dt);
        var hanging = new Posture { Lean = lean, Squat = _posture.Squat };
        var (yaw, pitch) = DirectionTo(LookAt, hanging);
        _posture = new Posture
        {
            Lean = lean,
            Squat = EaseToward(_posture.Squat, SquatGoal + breath, rate: 4.5f, dt),
            Waddle = 0.050f * _walkShare * MathF.Sin(_steps * MathF.PI),
            LeftFoot = Foot(side: 1),
            RightFoot = Foot(side: -1),
            LeftHand = MoveHand(_posture.LeftHand, LeftHandGoal, hanging, side: 1, dt),
            RightHand = MoveHand(_posture.RightHand, RightHandGoal, hanging, side: -1, dt),
            BagSide = BagSide,
            BagSwing = _posture.BagSwing,
            HeadYaw = EaseToward(_posture.HeadYaw, yaw, rate: 5, dt),
            HeadPitch = EaseToward(_posture.HeadPitch, pitch, rate: 5, dt),
            HeadRoll = EaseToward(_posture.HeadRoll, HeadRollGoal, rate: 4, dt),
        };
    }

    /// <summary>
    /// How far the head has to turn to see a place, in radians to the left and down. Both count from the chest, on
    /// which the head sits. In the world that would go wrong as soon as somebody bends down to something small: it is
    /// then right below the eyes, where there is no left and no right, and the head would shake between the two. Seen
    /// from a chest that has bent as well, it is simply ahead.
    /// </summary>
    (float Yaw, float Pitch) DirectionTo(Vector3? place, Posture body)
    {
        if (place is not { } point || !Matrix4x4.Invert(body.Chest * Placement, out var toChest))
            return (0, 0.04f - body.Lean * 0.5f);
        // From where the head is before it turns. One that aims from where it has just turned to chases itself.
        var line = Vector3.Transform(point, toChest) - PersonHead.Middle;
        float yaw = MathF.Atan2(line.X, line.Z);
        float down = -MathF.Atan2(line.Y, new Vector2(line.X, line.Z).Length());
        return (Math.Clamp(yaw, -FurthestLook, FurthestLook), Math.Clamp(down, -0.65f, 0.55f));
    }

    /// <summary>A hand on its way to where it is wanted. Without a goal it hangs from the shoulder.</summary>
    Vector3 MoveHand(Vector3 now, Vector3? goal, Posture body, int side, float dt)
    {
        bool carriesBag = side == BagSide;
        // The left hand goes forward together with the right foot.
        float swing = -side * 0.11f * _walkShare * MathF.Sin(_steps * MathF.PI);
        var hanging = carriesBag
            ? new Vector3(side * 0.315f, 0.665f, 0.115f + swing * 0.25f)
            : new Vector3(side * 0.330f, 0.600f, 0.045f + swing);
        var wanted = goal ?? Vector3.Transform(hanging, body.Chest);
        return now == default ? wanted : now + (wanted - now) * (1 - MathF.Exp(-8 * dt));
    }

    /// <summary>
    /// The sole: one step on the ground, sliding back under the body exactly as fast as she walks, and one through the
    /// air.
    /// </summary>
    Vector3 Foot(int side)
    {
        float round = (_steps + (side > 0 ? 0 : 1)) % 2;
        float ahead = round < 1 ? 0.5f - round : round - 1.5f;
        float lifted = round < 1 ? 0 : MathF.Sin((round - 1) * MathF.PI);
        return new Vector3(side * 0.085f, StepHeight * lifted * _walkShare, 0.02f + ahead * StepLength * _walkShare);
    }

    /// <summary>
    /// A pendulum is a spring: the further out it swings, the harder its weight pulls it back. Friction takes a share
    /// of its speed. Every step and every stop gives it a push.
    /// </summary>
    void SwingBag(float push, float dt)
    {
        const float pull = 24;
        const float friction = 1.8f;
        const float longestStep = 1 / 30f;      // seconds; in a crowd she may get her time in larger pieces
        float steps = 1.5f * _walkShare * MathF.Sin(_steps * MathF.PI);
        float swing = _posture.BagSwing;
        _bagSpeed += push;
        for (float left = dt; left > 0; left -= longestStep)
        {
            float step = MathF.Min(left, longestStep);
            _bagSpeed += (steps - pull * swing - friction * _bagSpeed) * step;
            swing += _bagSpeed * step;
        }
        _posture = _posture with { BagSwing = swing };
    }

    /// <summary>Call after <see cref="Update"/>, where the ground is soft.</summary>
    public void LeaveTracks(Stage stage)
    {
        const float shoeLength = 0.21f;
        _feet.StandAt(stage, Spot);
        for (int foot = 0; foot < 2; foot++)
        {
            var sole = Vector3.Transform(_posture.Foot(side: 1 - foot * 2), Placement);
            _feet.Put(stage, foot, sole, Yaw, PrintShape.Boot, shoeLength * _size);
        }
    }

    /// <param name="brightness">
    /// Above 1 for a place where the ground throws back more light than the shader knows of, such as snow.
    /// </param>
    public void Draw(Renderer renderer, float brightness = 1)
    {
        var tint = new Vector4(brightness, brightness, brightness, 1);
        _bodyMesh.Draw(renderer, Placement, tint: tint);
        _headMesh.Draw(renderer, HeadPlacement, tint: tint);
    }

    public void Dispose()
    {
        _bodyMesh.Dispose();
        _headMesh.Dispose();
    }
}
