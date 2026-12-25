using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos;

/// <summary>
/// The part of a story that is the same for every animal on four legs: standing, walking in a straight line, looking
/// at something, and sliding from one pose into the next. What happens is up to <see cref="Play"/>, a script as
/// described in <see cref="Screenplay"/>.
/// </summary>
/// <param name="size">Meters per animal unit.</param>
public abstract class AnimalCameo(FourLegged animal, float size) : Cameo
{
    const float FurthestLook = 1.25f;       // radians

    Screenplay? _script;
    float _speed;
    AnimalPose _poseGoal = animal.Pose;
    float _poseRate = 7;                    // how quickly it slides into the next pose
    Feet _feet = new(animal.SoleCount);

    /// <summary>The body that plays the part.</summary>
    protected FourLegged Animal { get; private set; } = animal;

    protected Stage? Stage { get; private set; }

    protected Vector3 Spot { get; set; }                // on the ground, below the middle of the animal
    protected Vector3 Direction { get; set; }           // the way it is going, length 1
    protected float Height { get; set; }                // above the ground, only while leaping
    protected float Tilt { get; set; }                  // radians, nose down
    protected float Roll { get; set; }                  // radians, about the line from tail to nose
    protected float Yaw { get; set; }
    protected float YawGoal { get; set; }
    protected float Time { get; private set; }          // seconds since it came in
    protected Vector3? LookAt { get; set; }

    /// <summary>True while something else already moves the head up and down, such as washing.</summary>
    protected virtual bool IsHeadBusy => false;

    /// <summary>What this pose is becoming.</summary>
    protected AnimalPose PoseGoal => _poseGoal;

    protected Vector3 Viewer => Stage?.View.Eye ?? default;

    /// <summary>The side of the animal that we see: 1 is its left. Facing right, that is its right.</summary>
    protected int NearSide => Direction.X > 0 ? -1 : 1;

    public override bool Done => _script is { IsOver: true };
    public override Vector3 Position => Spot + new Vector3(0, 0.6f + Height, 0);

    protected abstract IEnumerator<Beat> Play();

    /// <summary>Whatever moves all the time: a tail, an ear.</summary>
    protected virtual void Fidget(float dt) { }

    public override void Start(Stage stage, Random rng) => Stage = stage;

    protected void FaceAlong(Vector3 direction)
    {
        Direction = Vector3.Normalize(direction with { Y = 0 });
        Yaw = YawGoal = YawOf(Direction);
    }

    public override void Update(float dt)
    {
        Time += dt;
        _script ??= new Screenplay(Play());
        _script.Play(dt);

        float share = 1 - MathF.Exp(-_poseRate * dt);
        Animal.Pose = AnimalPose.Blend(Animal.Pose, _poseGoal, share);
        Yaw = Mathematics.EaseToward(Yaw, YawGoal, rate: 5, dt);
        TurnHead(dt);
        Fidget(dt);
        Animal.Reshape();
        LeaveTracks();
    }

    void LeaveTracks()
    {
        if (Stage is not { Footprints: not null } stage) return;
        var placement = Placement;
        _feet.StandAt(stage, Spot);
        for (int i = 0; i < Animal.SoleCount; i++)
        {
            var (shape, place, length) = Animal.Sole(i);
            _feet.Put(stage, i, Vector3.Transform(place, placement), Yaw, shape, length * size);
        }
    }

    /// <summary>
    /// Carries on at once in another body, for whoever can do such a thing. Both bodies have to be disposed of by the
    /// cameo that made them.
    /// </summary>
    protected void ChangeInto(FourLegged other, AnimalPose pose)
    {
        Animal = other;
        _feet = new Feet(other.SoleCount);
        other.Pose = _poseGoal = pose;
        other.Reshape();
    }

    // ---- Kinds of beats -----------------------------------------------------------------------------------

    protected void TakePose(AnimalPose pose, float rate = 7)
    {
        _poseGoal = pose;
        _poseRate = rate;
    }

    /// <summary>Holds a pose for a number of seconds.</summary>
    protected Beat Stay(float seconds, AnimalPose pose, float rate = 7) => dt =>
    {
        TakePose(pose, rate);
        _speed = 0;
        return (seconds -= dt) <= 0;
    };

    /// <summary>Walks in a straight line. The paws follow from the distance, never from the time.</summary>
    /// <param name="untilPawIsUp">Goes on a little further, until the front paw on our side is in mid-air.</param>
    protected Beat Go(Vector3 to, float speed, AnimalPose pose, bool untilPawIsUp = false) => dt =>
    {
        TakePose(pose);
        YawGoal = YawOf(Direction);
        _speed = Mathematics.EaseToward(_speed, speed, rate: 5, dt);
        float distance = _speed * dt;
        Spot += Direction * distance;
        if (Animal.Pose.StepLength > 0.1f) Animal.StepPhase += distance / (Animal.Pose.StepLength * size);

        bool hasArrived = Vector3.Dot(to - Spot, Direction) <= 0;
        return hasArrived && (!untilPawIsUp || Animal.StepHeight(NearSide) > 0.13f * pose.StepLength);
    };

    // ---- Details ------------------------------------------------------------------------------------------

    protected static float YawOf(Vector3 direction) => MathF.Atan2(direction.X, direction.Z);

    void TurnHead(float dt)
    {
        float yaw = 0;
        float pitch = 0;
        if (LookAt is { } point)
        {
            var eyes = Spot + new Vector3(0, Animal.Head.Y * size + Height, 0);
            var line = point - eyes;
            float flat = new Vector2(line.X, line.Z).Length();
            yaw = Math.Clamp(MathF.IEEERemainder(YawOf(line) - Yaw, MathF.Tau), -FurthestLook, FurthestLook);
            pitch = Math.Clamp(-MathF.Atan2(line.Y, flat), -0.7f, 0.5f) - _poseGoal.HeadPitch;
        }
        Animal.HeadYaw = Mathematics.EaseToward(Animal.HeadYaw, yaw, rate: 8, dt);
        if (!IsHeadBusy) Animal.ExtraHeadPitch = Mathematics.EaseToward(Animal.ExtraHeadPitch, pitch, rate: 8, dt);
    }

    /// <summary>From animal units around its paws to a place in the world, in meters.</summary>
    protected virtual Matrix4x4 Placement
    {
        get
        {
            float ground = Stage?.Ground(Spot.X, Spot.Z) ?? 0;
            // Tilt around the middle of the body, not around the paws.
            var middle = new Vector3(0, 0.4f, 0);
            return Matrix4x4.CreateTranslation(-middle)
                * Matrix4x4.CreateRotationZ(Roll)
                * Matrix4x4.CreateRotationX(Tilt)
                * Matrix4x4.CreateTranslation(middle)
                * Matrix4x4.CreateScale(size)
                * Matrix4x4.CreateRotationY(Yaw)
                * Matrix4x4.CreateTranslation(Spot with { Y = ground + Height });
        }
    }

    public override void Draw(Renderer renderer) => Animal.Draw(renderer, Placement);

    public override void Dispose() => Animal.Dispose();
}
