using System.Numerics;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Penguins;

/// <summary>What a penguin can do with both feet on the ground, as beats for a <see cref="Screenplay"/>.</summary>
static class Acts
{
    public const float WalkSpeed = 0.85f;       // meters per second

    public static void Rest(Penguin penguin)
    {
        penguin.FlapRate = penguin.FlapWidth = 0;
        penguin.RaiseGoal = 0.14f;
        penguin.LookAhead();
    }

    public static Beat Until(Func<bool> condition) => _ => condition();

    public static Beat Watch(Penguin penguin, Func<Vector3> what, float seconds) => dt =>
    {
        penguin.LookAt(what());
        return (seconds -= dt) <= 0;
    };

    /// <summary>Looks at something that moves, and turns the rest of itself when the neck is no longer
    /// enough.</summary>
    public static Beat Follow(Penguin penguin, Func<Vector3> what, Func<bool> until) => _ =>
    {
        penguin.LookAt(what());
        if (MathF.Abs(penguin.HeadYawGoal) > 1.1f) penguin.YawGoal = penguin.Yaw + penguin.HeadYawGoal * 0.6f;
        return until();
    };

    public static Beat Walk(Penguin penguin, Vector2 goal, float speed = WalkSpeed) =>
        dt => penguin.WalkTo(goal, speed, dt);

    public static Beat WalkFor(Penguin penguin, Vector2 goal, float seconds) => dt =>
    {
        penguin.WalkTo(goal, WalkSpeed, dt);
        return (seconds -= dt) <= 0;
    };

    public static Beat Flap(Penguin penguin, float seconds, float rate, float width)
    {
        penguin.RaiseGoal = 1.4f;
        return dt =>
        {
            penguin.FlapRate = rate;
            penguin.FlapWidth = width;
            if ((seconds -= dt) > 0) return false;
            penguin.FlapWidth = 0;
            return true;
        };
    }

    public static Beat Bow(Penguin penguin, float seconds)
    {
        float elapsed = 0;
        penguin.LookAhead();
        return dt =>
        {
            elapsed += dt;
            float share = elapsed / seconds;
            float down = SmoothStep(0, 0.35f, share) * SmoothStep(1, 0.7f, share);
            penguin.Lean = 0.55f * down;
            penguin.HeadPitchGoal = 0.5f * down;
            penguin.RaiseGoal = 0.14f + 0.9f * down;
            return elapsed >= seconds;
        };
    }
}
