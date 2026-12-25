using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos.Rain;

/// <summary>
/// What the wind does with an umbrella. In the air it is a pendulum: the heavy handle hangs below the cloth and swings
/// to and fro. Once it has got stuck somewhere it is a spring: it leans over, goes too far, comes back, and calms down.
/// </summary>
sealed class UmbrellaInWind(Umbrella umbrella)
{
    /// <summary>
    /// The whole umbrella swings as if it hung from a string of this many meters. How long one swing takes depends on
    /// nothing else: not on the weight, and not on how far it swings. Galileo noticed that under a lamp in church.
    /// </summary>
    const float StringLength = 3.4f;
    const float Gravity = 9.8f;             // meters per second, per second

    const float MostLean = 0.55f;           // radians; somebody may be standing on it

    const float Stiffness = 42;             // of what it is stuck in
    const float Brake = 3.4f;

    static readonly float SwingRate = MathF.Sqrt(Gravity / StringLength);   // radians per second; the law of Huygens

    float _swingTime;
    Vector2 _leanSpeed;                     // radians per second

    /// <summary>How it wants to stand once it stands.</summary>
    public Vector2 RestingLean { get; set; }

    /// <summary>Follows a row of points through the air, and swings along the way.</summary>
    /// <param name="way">Where the handle would be if it did not swing.</param>
    /// <param name="swing">Radians to either side.</param>
    /// <param name="isLanding">True comes to rest at the end, false starts from rest.</param>
    public Beat Sail(Vector3[] way, float seconds, float swing, bool isLanding)
    {
        const float haste = 1.4f;           // 1 is an even speed, more spends more time at the slow end
        const float moment = 0.02f;         // share of the way; to see where it is going
        const float pull = 0.045f;          // radians of lean per meter per second: the wind has it by the cloth
        float elapsed = 0;
        float turnAtStart = umbrella.Turn;
        var leanAtStart = umbrella.Lean;

        Vector3 WayAt(float progress)
        {
            float along = isLanding ? 1 - MathF.Pow(1 - progress, haste) : MathF.Pow(progress, haste);
            return Mathematics.PointOnCurve(way, along * (way.Length - 1));
        }

        return dt =>
        {
            elapsed += dt;
            _swingTime += dt;
            float progress = MathF.Min(elapsed / seconds, 1);
            float freedom = isLanding
                ? Mathematics.SmoothStep(1, 0.70f, progress)
                : Mathematics.SmoothStep(0.15f, 0.45f, progress);
            var speed = (WayAt(MathF.Min(progress + moment, 1)) - WayAt(progress)) / (moment * seconds);
            var hanging = SwingAt(_swingTime) * swing * freedom;

            // Below its string it hangs like the clapper of a bell: at the right end of a swing it leans to the left.
            umbrella.Foot = WayAt(progress) + StringLength * new Vector3(
                MathF.Sin(hanging.X), 2 - MathF.Cos(hanging.X) - MathF.Cos(hanging.Y), MathF.Sin(hanging.Y));
            var lean = new Vector2(speed.X, speed.Z) * pull * freedom - hanging;
            if (lean.Length() > MostLean) lean *= MostLean / lean.Length();
            float letGo = isLanding ? 1 : Mathematics.SmoothStep(0, 0.12f, progress);
            umbrella.Lean = Vector2.Lerp(leanAtStart, lean, letGo);
            umbrella.Turn = turnAtStart + 1.6f * Mathematics.SmoothStep(0, 1, progress);
            _leanSpeed = Vector2.Zero;
            return progress >= 1;
        };
    }

    /// <summary>Mostly from side to side, and a little to and fro at another pace, so no two swings are alike.
    /// </summary>
    static Vector2 SwingAt(float time) =>
        new(MathF.Sin(time * SwingRate), 0.45f * MathF.Sin(time * SwingRate * 0.77f + 1));

    /// <summary>The wind lets go of it for a moment, and that is all it takes.</summary>
    /// <param name="floor">The height at which the handle stops, in meters.</param>
    public Beat Drop(float floor)
    {
        const float cushion = 0.6f;         // so much of its weight is left; the cloth carries the rest
        float speed = 0;
        return dt =>
        {
            speed += Gravity * cushion * dt;
            float height = MathF.Max(umbrella.Foot.Y - speed * dt, floor);
            umbrella.Foot = umbrella.Foot with { Y = height };
            return height <= floor;
        };
    }

    /// <summary>A push, for example by somebody who sits down on it. In radians per second.</summary>
    public void Nudge(Vector2 push) => _leanSpeed += push;

    /// <summary>
    /// Call every frame while it stands. A spring pulls harder the further it is from where it wants to be, and a brake
    /// pulls harder the faster it goes. Together they are how nearly everything wobbles.
    /// </summary>
    public void Stand(float dt)
    {
        var pull = (RestingLean - umbrella.Lean) * Stiffness - _leanSpeed * Brake;
        _leanSpeed += pull * dt;
        umbrella.Lean += _leanSpeed * dt;
    }
}
