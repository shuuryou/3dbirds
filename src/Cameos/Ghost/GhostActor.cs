using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Ghost;

/// <summary>
/// Everything the ghost can do: float, rise, sit, jump, run into a wall. Each of these is a <see cref="Beat"/>, a
/// line in a script; <see cref="BedsheetGhost"/> is the script.
/// </summary>
sealed class GhostActor(Stage stage) : IDisposable
{
    public const float Underground = -3.2f; // meters; so far down that nothing of it shows

    const float GlideSpeed = 3.0f;          // meters per second
    const float FleeSpeed = 15;
    const float LayerOpacity = 0.36f;       // through one layer of cloth; there are two
    const float WrongWayRound = 2.5f;       // radians
    const float RoomForStone = 1.45f;       // meters from the middle of a stone to the middle of the sheet

    readonly Bedsheet _sheet = new();
    GhostPose _poseGoal = GhostPose.Float;
    float _poseRate = 5;
    Vector3 _spot;                          // on the ground
    Vector3 _lastSpot;
    Vector3 _trail;
    float _lift = Underground;              // above the ground
    float _hover = 1;                       // the share of its floating up and down
    float _shiver;
    float _yaw;
    float _yawGoal;
    float _time;

    public Vector3 Position => _spot + new Vector3(0, 1.4f + _lift, 0);

    /// <summary>
    /// Things on the way, as (x, z). It could go through them. The sheet could not, and would hang on the first cross.
    /// </summary>
    public IReadOnlyList<Vector2> Stones { get; init; } = [];

    Vector3 Viewer => stage.View.Eye;

    /// <summary>Somewhere else at once. Only while nobody can see it.</summary>
    public void Appear(Vector3 point) => _spot = _lastSpot = OnGround(point);

    /// <summary>The eyes end up at the back of the head, in the direction of the wall.</summary>
    public void PutSheetOnWrong()
    {
        _sheet.HolesTurned = WrongWayRound;
        _yaw = _yawGoal = YawTo(Viewer);
        _hover = 1;
    }

    public void TakePose(GhostPose pose, float rate = 5)
    {
        _poseGoal = pose;
        _poseRate = rate;
    }

    public void LookAt(Vector3 point) => _yawGoal = YawTo(point);

    float YawTo(Vector3 point) => MathF.Atan2(point.X - _spot.X, point.Z - _spot.Z);

    public Beat Hold(float seconds, GhostPose pose, float rate = 5, float shiver = 0) => dt =>
    {
        TakePose(pose, rate);
        _shiver = shiver;
        seconds -= dt;
        if (seconds <= 0) _shiver = 0;
        return seconds <= 0;
    };

    public Beat LookToward(Vector3 point, float seconds) => dt =>
    {
        LookAt(point);
        return (seconds -= dt) <= 0;
    };

    /// <summary>Straight up or down, through grass, earth and stone.</summary>
    public Beat Rise(float seconds, float to)
    {
        float from = _lift;
        bool hasBegun = false;
        float elapsed = 0;
        return dt =>
        {
            if (!hasBegun) from = _lift;
            hasBegun = true;
            elapsed += dt;
            _lift = float.Lerp(from, to, SmoothStep(0, seconds, elapsed));
            return elapsed >= seconds;
        };
    }

    public Beat GlideTo(Vector3 to, GhostPose? pose = null, float speed = GlideSpeed)
    {
        Vector3? from = null;
        float elapsed = 0;
        float seconds = 1;
        return dt =>
        {
            TakePose(pose ?? GhostPose.Float);
            if (from is not { } start)
            {
                from = start = _spot;
                seconds = MathF.Max(Vector3.Distance(start, to) / speed, 0.8f);
                LookAt(to);
            }
            elapsed += dt;
            _spot = OnGround(AroundStones(start, to, SmoothStep(0, seconds, elapsed)));
            return elapsed >= seconds;
        };
    }

    /// <summary>
    /// A straight line that makes way: where it passes a stone too closely it bulges to the side, most of all right
    /// next to the stone, and less before and after it.
    /// </summary>
    Vector3 AroundStones(Vector3 from, Vector3 to, float share)
    {
        const float swerve = 1.5f;          // meters before the stone where it begins to make way
        var start = new Vector2(from.X, from.Z);
        var line = new Vector2(to.X, to.Z) - start;
        float length = line.Length();
        if (length < 0.1f) return to;
        var ahead = line / length;
        var left = new Vector2(ahead.Y, -ahead.X);
        float along = share * length;
        float aside = 0;
        foreach (var stone in Stones)
        {
            float stoneAlong = Vector2.Dot(stone - start, ahead);
            float stoneAside = Vector2.Dot(stone - start, left);
            float tooClose = RoomForStone - MathF.Abs(stoneAside);
            if (tooClose <= 0 || stoneAlong < -swerve || stoneAlong > length + swerve) continue;
            float distance = (along - stoneAlong) / swerve;
            float push = tooClose * MathF.Exp(-distance * distance);
            aside += stoneAside > 0 ? -push : push;
        }
        // Both ends stay where they are.
        aside *= SmoothStep(0, 1, along) * SmoothStep(0, 1, length - along);
        var place = start + ahead * along + left * aside;
        return new Vector3(place.X, 0, place.Y);
    }

    /// <summary>Down on the stone, and a sigh that can be seen from the back row.</summary>
    public Beat SitDown(Vector3 seat, float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            LookAt(Viewer);
            float top = seat.Y - _spot.Y;
            _lift = EaseToward(_lift, top, rate: 3, dt);
            _hover = EaseToward(_hover, 0, rate: 4, dt);
            float breath = SmoothStep(0.9f, 1.4f, elapsed) * SmoothStep(2.2f, 1.6f, elapsed);
            TakePose(GhostPose.Seated with { Height = 1.25f + 0.22f * breath, Bow = 0.8f - 0.4f * breath }, rate: 6);
            return elapsed >= seconds;
        };
    }

    /// <summary>Straight up in the air, sheet and all, and round to us so that we do not miss its face.</summary>
    public Beat Jump(float seconds)
    {
        float elapsed = 0;
        float from = _lift;
        return dt =>
        {
            if (elapsed == 0) from = _lift;
            TakePose(GhostPose.Fright, rate: 22);
            LookAt(Viewer);
            _yaw = _yawGoal - MathF.IEEERemainder(_yawGoal - _yaw, MathF.Tau) * MathF.Exp(-12 * dt);
            _shiver = 0.05f;
            elapsed += dt;
            float progress = MathF.Min(elapsed / seconds, 1);
            _lift = from + 1.5f * 4 * progress * (1 - progress);
            return progress >= 1;
        };
    }

    /// <summary>With its head down and its eyes on the owl behind it. Hence the wall.</summary>
    public Beat RunInto(Vector3 target, Vector3 outOfWall)
    {
        float speed = 0;
        float run = 0;                      // meters so far
        Vector3? from = null;
        return dt =>
        {
            var start = from ??= _spot;
            float length = ((target - start) with { Y = 0 }).Length();
            TakePose(GhostPose.Flee, rate: 14);
            _shiver = 0;
            LookAt(target);
            speed = EaseToward(speed, FleeSpeed, rate: 5, dt);
            _lift = EaseToward(_lift, 0.45f, rate: 5, dt);
            run += speed * dt;
            if (run < length)
            {
                _spot = OnGround(AroundStones(start, target, run / length));
                return false;
            }
            _spot = OnGround(target);
            _yaw = _yawGoal = MathF.Atan2(-outOfWall.X, -outOfWall.Z);
            _trail = Vector3.Zero;
            _sheet.Pose = GhostPose.Splat;
            return true;
        };
    }

    /// <summary>First very slowly, and then all of it at once.</summary>
    public Beat SlideDown(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            TakePose(GhostPose.Sliding, rate: 0.6f + 3.5f * elapsed / seconds);
            _lift = EaseToward(_lift, 0, rate: 3.5f * elapsed / seconds, dt);
            return elapsed >= seconds;
        };
    }

    /// <summary>A bump that wanders about below the cloth, first here, then there.</summary>
    public Beat Grope(Vector3 outOfWall, float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            _spot = OnGround(_spot + outOfWall * 0.35f * dt);
            _lift = EaseToward(_lift, 0, rate: 6, dt);
            _sheet.BumpAt = new Vector2(MathF.Sin(elapsed * 4.1f) * 0.5f, MathF.Sin(elapsed * 2.7f + 1) * 0.4f);
            _sheet.BumpHeight = 0.42f * SmoothStep(0, 0.3f, elapsed) * SmoothStep(seconds, seconds - 0.3f, elapsed);
            return elapsed >= seconds;
        };
    }

    /// <summary>It pulls the sheet round until there is something to see again.</summary>
    public Beat TurnSheet(float seconds) =>
        Beats.Slide(seconds, from: WrongWayRound, to: 0, value => _sheet.HolesTurned = value);

    /// <summary>Two little hops. Four hundred years, and tonight it worked.</summary>
    public Beat Rejoice(float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            TakePose(GhostPose.Proud, rate: 9);
            _lift = 0.15f + 0.42f * MathF.Abs(MathF.Sin(elapsed / seconds * MathF.Tau));
            return elapsed >= seconds;
        };
    }

    // ---- Every frame --------------------------------------------------------------------------------------

    Vector3 OnGround(Vector3 point) => stage.OnGround(point.X, point.Z);

    public void Update(float dt)
    {
        _time += dt;
        _sheet.Pose = GhostPose.Blend(_sheet.Pose, _poseGoal, 1 - MathF.Exp(-_poseRate * dt));
        // The short way round, also from 170 degrees to -170.
        _yaw += MathF.IEEERemainder(_yawGoal - _yaw, MathF.Tau) * (1 - MathF.Exp(-6 * dt));

        // The hem follows a little later than the head: it hangs in the air where the ghost has just been.
        var velocity = ((_spot - _lastSpot) / dt) with { Y = 0 };
        _lastSpot = _spot;
        var lag = Vector3.Transform(velocity * -0.11f, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -_yaw));
        _trail = Vector3.Lerp(_trail, lag, 1 - MathF.Exp(-7 * dt));
        _sheet.Trail = _trail;
        _sheet.Reshape(dt);
    }

    Matrix4x4 Placement
    {
        get
        {
            var tremble = new Vector3(MathF.Sin(_time * 61), 0, 0) * _shiver;
            float floating = 0.09f * MathF.Sin(_time * 1.9f) * _hover * SmoothStep(-0.2f, 0.2f, _lift);
            return Matrix4x4.CreateTranslation(tremble)
                * Matrix4x4.CreateRotationY(_yaw)
                * Matrix4x4.CreateTranslation(_spot + new Vector3(0, _lift + floating, 0));
        }
    }

    public void Draw(Renderer renderer) => _sheet.DrawPeg(renderer, Placement);

    public void DrawTransparent(Renderer renderer) =>
        _sheet.Draw(renderer, Placement, Viewer, LayerOpacity);

    public void Dispose() => _sheet.Dispose();
}
