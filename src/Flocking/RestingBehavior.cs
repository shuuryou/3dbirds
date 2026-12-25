using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>
/// What birds do while they sit: look around, peck, shuffle, and hop to a better place. Those that walk, stroll about
/// if they are on the ground.
/// </summary>
public sealed class RestingBehavior(Stage stage, PerchMap perches, Random rng)
{
    const float FurthestLook = 1.9f;        // radians; a bird can look almost behind itself
    const float LongestStroll = 4.5f;       // meters
    const float StoppingDistance = 0.1f;    // meters; from here on it slows down

    public static void LookAt(Bird bird, Vector3 point)
    {
        float direction = MathF.Atan2(point.X - bird.Position.X, point.Z - bird.Position.Z) - bird.SittingYaw;
        // IEEERemainder picks the short way around: 350 degrees to the left is 10 to the right.
        bird.HeadYawGoal = Math.Clamp(MathF.IEEERemainder(direction, MathF.Tau), -FurthestLook, FurthestLook);
    }

    public void Fidget(Bird bird, float dt, bool mayHop)
    {
        bool isWalker = bird.Species.Flight.WalkingSpeed > 0 && IsOnGround(bird.Perch);
        if (isWalker && bird.WalkShare > 0.1f) return;          // one thing at a time

        bird.IdleTimer -= dt * bird.Species.Flight.Restlessness;
        if (bird.IdleTimer > 0) return;
        if (isWalker)
        {
            bool isWader = bird.Species.Shape.HeadFeeding != null && !bird.Species.Flight.CallsOut;
            if (isWader) PassTimeWading(bird, mayHop);
            else PassTimeOnFoot(bird, mayHop);
            return;
        }
        bird.IdleTimer = 0.6f + rng.NextSingle() * 3.2f;

        float choice = rng.NextSingle();
        if (choice < 0.72f)
            bird.HeadYawGoal = (rng.NextSingle() - 0.5f) * 2.4f;
        else if (choice < 0.84f)
            bird.Peck = 1.0f;
        else if (choice < 0.92f && bird.Perch.Facing == null)
            bird.SittingYaw += (rng.NextSingle() - 0.5f) * 1.6f;
        else if (mayHop && bird.Huddle == null)
            HopToNeighbor(bird);
    }

    void HopToNeighbor(Bird bird)
    {
        if (perches.FindNeighbor(bird) is not var (index, distance)) return;
        perches.Release(bird);
        perches.Claim(bird, bird.Side, index);
        var leap = new Vector3(0, 2.2f, 0) + (bird.Seat - bird.Position) * 0.8f;
        var touchDown = new Vector3(0, -1.2f, 0);
        bird.Curve = new LandingCurve(bird.Position, leap, bird.Seat, touchDown, 0.32f + distance * 0.16f);
        bird.Enter(BirdMode.Hop);
    }

    // ---- On foot ------------------------------------------------------------------------------------------

    public bool IsOnGround(Perch perch) =>
        MathF.Abs(perch.Position.Y - stage.Ground(perch.Position.X, perch.Position.Z)) < 0.05f;

    void PassTimeOnFoot(Bird bird, bool mayStroll)
    {
        bird.IdleTimer = 0.4f + rng.NextSingle() * 1.8f;
        float choice = rng.NextSingle();
        if (choice < 0.30f)
            bird.Peck = 1;
        else if (choice < 0.55f)
            bird.HeadYawGoal = (rng.NextSingle() - 0.5f) * 2;
        else if (mayStroll)
            StartStroll(bird);
    }

    /// <summary>Mostly breakfast, for as long as half a minute. Otherwise it stands about, if possible on one leg.
    /// </summary>
    void PassTimeWading(Bird bird, bool mayStroll)
    {
        bird.IdleTimer = 1 + rng.NextSingle() * 2;
        bird.RestsLeg = false;
        float choice = rng.NextSingle();
        if (choice < 0.42f)
        {
            bird.FeedingLeft = 4 + rng.NextSingle() * 9;
            bird.IdleTimer += bird.FeedingLeft * bird.Species.Flight.Restlessness;
        }
        else if (choice < 0.42f + bird.Species.Flight.OnOneLeg)
        {
            bird.RestsLeg = true;
            bird.IdleTimer += 2 + rng.NextSingle() * 4;
            bird.HeadYawGoal = (rng.NextSingle() - 0.5f) * 2;
        }
        else if (mayStroll)
        {
            StartStroll(bird);
        }
    }

    /// <summary>
    /// Only claims another place on the ground and turns toward it. Since the bird is not there yet,
    /// <see cref="Walk"/> takes it there.
    /// </summary>
    void StartStroll(Bird bird)
    {
        bool IsWithinReach(Perch perch) =>
            Vector3.Distance(perch.Position, bird.Perch.Position) < LongestStroll
            && IsOnGround(perch)
            && IsPathClear(bird.Perch.Position, perch.Position);
        if (perches.FindFreeWhere(bird.Side, IsWithinReach) is not { } index) return;

        perches.Release(bird);
        perches.Claim(bird, bird.Side, index);
        var direction = bird.Seat - bird.Position;
        bird.SittingYaw = MathF.Atan2(direction.X, direction.Z);
        bird.HeadYawGoal = 0;
    }

    /// <summary>Nobody walks through a lamp post: compares the nearest point of the path with every obstacle.</summary>
    public bool IsPathClear(Vector3 from, Vector3 to)
    {
        var path = (to - from) with { Y = 0 };
        foreach (var obstacle in stage.Obstacles)
        {
            var toObstacle = (obstacle.Center - from) with { Y = 0 };
            float along = Math.Clamp(Vector3.Dot(toObstacle, path) / path.LengthSquared(), 0, 1);
            float distance = Vector3.Distance(toObstacle, path * along);
            if (distance < MathF.Min(obstacle.Radii.X, obstacle.Radii.Z)) return false;
        }
        return true;
    }

    /// <summary>
    /// Brings a bird that is not at its place a little closer to it. It turns first, and walks only as far as it is
    /// facing the right way. The steps follow from the distance, so the feet never slide.
    /// </summary>
    public void Walk(Bird bird, float dt)
    {
        var toSeat = (bird.Seat - bird.Position) with { Y = 0 };
        float left = toSeat.Length();
        bird.WalkShare = Mathematics.EaseToward(bird.WalkShare, left > StoppingDistance ? 1 : 0, rate: 8, dt);
        if (left < 0.01f)
        {
            bird.Position = bird.Seat;
            return;
        }
        var direction = toSeat / left;
        float facing = MathF.Max(Vector3.Dot(Vector3.Transform(Vector3.UnitZ, bird.Rotation), direction), 0);
        float speed = bird.Species.Flight.WalkingSpeed * bird.Shrinkage * MathF.Max(bird.WalkShare, 0.2f) * facing;
        float distance = MathF.Min(speed * dt, left);
        bird.Position += direction * distance;
        bird.Position.Y = stage.Ground(bird.Position.X, bird.Position.Z) + bird.FootDrop;
        bird.StepsWalked += distance / (Gait.StepLength * bird.Size);
    }
}
