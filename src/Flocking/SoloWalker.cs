using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>A <see cref="SoloBird"/> that also gets about on foot, or on top of somebody or something else.</summary>
/// <param name="topSpeed">On foot, in meters per second.</param>
public class SoloWalker(Stage stage, BirdSpecies species, Random rng, float scale, float topSpeed)
    : SoloBird(stage, species, rng, scale)
{
    const float Arrived = 0.05f;            // meters
    const float CalmSteps = 3.5f;           // per second; with more than that the nodding of its head gets frantic
    const float LongestStride = 1.7f;       // compared with an ordinary step

    readonly Stage _stage = stage;
    float _speed;
    bool _isRiding;

    /// <summary>On the ground. It goes there as fast as is necessary, and may be moved all the time.</summary>
    public Vector3 Goal { get; set; }

    /// <summary>Which way it faces once it is there, in radians: 0 is toward the viewer.</summary>
    public float YawThere { get; set; }

    /// <summary>Body length in meters.</summary>
    public float Size => Bird.Size;

    public Vector3 BillTip => Bird.BillTip;

    /// <summary>From its feet to the tip of its bill, in meters: how far ahead, and how high.</summary>
    public (float Ahead, float Up) Bill => (Bird.Rig.BillTip.Z * Size, Bird.Rig.BillTip.Y * Size + Bird.FootDrop);
    public Vector3 Feet => Bird.Position - new Vector3(0, Bird.FootDrop, 0);
    public bool IsThere => ((Goal - Feet) with { Y = 0 }).Length() < Arrived * 2;

    /// <summary>Puts it there at once. For when nobody can see it.</summary>
    public void AppearAt(Vector3 feet, float yaw)
    {
        Goal = feet;
        YawThere = yaw;
        Appear(feet, yaw);
    }

    /// <summary>
    /// For a ride, on somebody's hat for example: call it every frame with the place for its feet.
    /// <see cref="HopDown"/> ends it.
    /// </summary>
    public void RideOn(Vector3 seat, float yaw)
    {
        _isRiding = true;
        Goal = seat;
        if (!IsHere) Appear(seat, yaw);
        Bird.Perch = new Perch(seat, Vector3.UnitY);
        Bird.Position = Bird.Seat;
        Bird.SittingYaw = yaw;
    }

    /// <summary>Flies down to the ground, and is on foot again from there.</summary>
    public void HopDown(Vector3 feet, float yaw)
    {
        _isRiding = false;
        Goal = feet;
        YawThere = yaw;
        Bird.FlyTo(feet);
        Bird.SittingYaw = yaw;
    }

    /// <summary>Bows down to pick at something.</summary>
    public void Peck() => Bird.Peck = 1;

    public void LookAhead() => Bird.HeadYawGoal = 0;

    public override void Update(float dt)
    {
        base.Update(dt);
        if (!_isRiding && IsSitting) Walk(dt);
    }

    /// <summary>Faster the further behind it is, so it keeps up with anybody without knowing how fast they go.
    /// </summary>
    void Walk(float dt)
    {
        var way = (Goal - Feet) with { Y = 0 };
        float left = way.Length();
        float wanted = left > Arrived ? MathF.Min(0.25f + left * 2.2f, topSpeed) : 0;
        _speed = Mathematics.EaseToward(_speed, wanted, rate: 7, dt);
        Bird.WalkShare = Mathematics.EaseToward(Bird.WalkShare, left > Arrived ? 1 : 0, rate: 9, dt);
        if (left <= Arrived)
        {
            Bird.SittingYaw = YawThere;
            return;
        }
        var direction = way / left;
        Bird.SittingYaw = MathF.Atan2(direction.X, direction.Z);
        // Turns first, and walks only as far as it is facing the right way.
        float facing = MathF.Max(Vector3.Dot(Vector3.Transform(Vector3.UnitZ, Bird.Rotation), direction), 0);
        float distance = MathF.Min(_speed * facing * dt, left);
        var feet = Feet + direction * distance;
        Bird.Position = _stage.OnGround(feet.X, feet.Z) + new Vector3(0, Bird.FootDrop, 0);
        ChooseGait();
        Bird.StepsWalked += distance / (Gait.StepLength * Bird.Stride * Bird.Size);
    }

    /// <summary>
    /// Whoever is in a hurry makes longer steps at first. Only when that is not enough, there are more of them, and
    /// then it runs.
    /// </summary>
    void ChooseGait()
    {
        float ordinarySteps = _speed / (Gait.StepLength * Bird.Size);       // per second
        Bird.Stride = Math.Clamp(ordinarySteps / CalmSteps, 1, LongestStride);
        Bird.Running = Mathematics.SmoothStep(CalmSteps, CalmSteps * 1.5f, ordinarySteps / Bird.Stride);
    }
}
