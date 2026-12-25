using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Penguins;

/// <summary>What a penguin can do without its feet on the ground: over the ramp, into the sea, and out of
/// it.</summary>
sealed class Leaps(Stage stage, SnowRamp ramp, Splashes water)
{
    public const float Gravity = 13;        // meters per second, per second; more than the real one, for a stone
    const float QuarterTurn = MathF.PI / 2;
    const float Deep = -4;                  // where nobody can see it

    /// <summary>Slowly at first. Then faster than anybody has ever seen a penguin run.</summary>
    public Beat RunUp(Penguin penguin, float seconds)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            float share = MathF.Min(elapsed / seconds, 1);
            float along = 0.25f * share + 0.75f * share * share * share;
            var place = ramp.PointAt(along);
            float run = Vector3.Distance(place, penguin.Feet);
            penguin.Waddle(run * 0.75f, dt);
            penguin.Feet = Vector3.Lerp(penguin.Feet, place, MathF.Min(elapsed * 6, 1));
            penguin.Squash *= MathF.Exp(-9 * dt);
            penguin.Lean = 0.30f * SmoothStep(0, 0.25f, share);
            penguin.Wind = share;
            return share >= 1;
        };
    }

    /// <summary>For those who have seen how it is done: just over the edge, one after the other.</summary>
    public Beat JumpOff(Penguin penguin)
    {
        var velocity = new Vector3(ramp.Heading * 2.3f, 2.1f, 0);
        return dt =>
        {
            velocity.Y -= Gravity * dt;
            penguin.Feet += velocity * dt;
            penguin.Lean *= MathF.Exp(-5 * dt);
            penguin.FlapRate = 7;
            penguin.FlapWidth = 0.6f;
            penguin.FeetBack = 0.4f;
            if (penguin.Feet.Y > 0) return false;
            water.Splash(penguin.Feet, strength: 0.55f);
            Submerge(penguin);
            return true;
        };
    }

    /// <summary>What penguins do anyway when they are in a hurry: out for a breath, and in again.</summary>
    public Beat Leap(Penguin penguin, Vector2 from, Vector2 to, float height, float seconds)
    {
        float elapsed = 0;
        var start = new Vector3(from.X, -0.5f, from.Y);
        var end = new Vector3(to.X, -0.5f, to.Y);
        bool hasBegun = false;
        return dt =>
        {
            if (!hasBegun)
            {
                hasBegun = true;
                penguin.Yaw = penguin.YawGoal = MathF.Atan2(to.X - from.X, to.Y - from.Y);
                penguin.FeetBack = 1;
                penguin.RaiseGoal = 0.6f;
                water.Splash(start, strength: 0.35f);
            }
            elapsed += dt;
            float share = MathF.Min(elapsed / seconds, 1);
            FlyAlong(penguin, start, end, height + 0.5f, share);
            if (share < 1) return false;
            water.Splash(end, strength: 0.3f);
            Submerge(penguin);
            return true;
        };
    }

    /// <summary>The way home for every penguin: straight up out of the sea, and down on both feet.</summary>
    public Beat LeapAshore(Penguin penguin, Vector2 from, Vector2 to)
    {
        const float seconds = 0.95f;
        const float height = 1.5f;          // above the straight line between the two
        float elapsed = 0;
        var start = new Vector3(from.X, -1, from.Y);
        var end = stage.OnGround(to.X, to.Y);
        bool hasBegun = false;
        return dt =>
        {
            if (!hasBegun)
            {
                hasBegun = true;
                penguin.Yaw = penguin.YawGoal = MathF.Atan2(to.X - from.X, to.Y - from.Y);
                penguin.FlapWidth = 0;
                water.Splash(start with { Y = 0 }, strength: 0.4f);
            }
            elapsed += dt;
            float share = MathF.Min(elapsed / seconds, 1);
            penguin.Feet = Vector3.Lerp(start, end, share) + new Vector3(0, height * 4 * share * (1 - share), 0);
            penguin.Flight = 0.55f * SmoothStep(0.9f, 0.4f, share);
            penguin.FeetBack = SmoothStep(0.8f, 0.4f, share);
            penguin.RaiseGoal = 1.1f;
            penguin.Wind = 0.6f * (1 - share);
            // Knees, if it had any.
            float after = elapsed - seconds;
            penguin.Squash = after < 0 ? 0 : 0.30f * MathF.Exp(-7 * after) * MathF.Cos(after * 15);
            return after > 0.6f;
        };
    }

    /// <summary>A parabola from the water back into the water, with the bill always in the direction of
    /// travel.</summary>
    public static void FlyAlong(Penguin penguin, Vector3 from, Vector3 to, float height, float share)
    {
        var way = to - from;
        // The body turns about its middle, but it is the feet that we have to place.
        var middle = from + way * share + new Vector3(0, height * 4 * share * (1 - share), 0);
        float climb = MathF.Atan2(height * 4 * (1 - 2 * share), new Vector2(way.X, way.Z).Length());
        penguin.Flight = QuarterTurn - climb;
        // lying down, it bends its neck to look ahead
        penguin.HeadPitchGoal = -Math.Clamp(penguin.Flight, 0, 1.1f);
        penguin.Feet = middle - new Vector3(0, 0.45f * Penguin.Height, 0);
    }

    public static void Submerge(Penguin penguin)
    {
        penguin.Feet = penguin.Feet with { Y = Deep };
        penguin.Lean = penguin.Roll = penguin.Squash = penguin.FlapWidth = 0;
        penguin.IsFalling = false;
        penguin.LookAhead();
    }
}
