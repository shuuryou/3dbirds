using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>
/// Combines boid separation, alignment and cohesion (Reynolds, 1987) with route following and obstacle
/// avoidance. Each term contributes to acceleration.
/// </summary>
/// <param name="speed">Cruising speed in meters per second, which also sets the strength of the pushes.</param>
public sealed class Steering(Stage stage, List<Bird> birds, float speed, Formation formation)
{
    const float ObstacleMargin = 1.2f;      // meters to stay clear of things
    const float LookAhead = 0.35f;          // seconds
    const float LowestFlight = 1.4f;        // meters above the ground

    readonly bool _isLine = formation != Formation.Cloud;

    /// <summary>The acceleration for this moment, in meters per second per second.</summary>
    public Vector3 Steer(Bird bird, Vector3 goal, float time)
    {
        var push = PushToGoal(bird, goal);
        push = AddNeighbors(bird, push);
        push += Whim(bird, time);
        push = AddObstacles(bird, push);

        float lowest = stage.Ground(bird.Position.X, bird.Position.Z) + LowestFlight;
        if (bird.Position.Y < lowest) push.Y += (lowest - bird.Position.Y) * 14;

        float strongest = speed * 3.6f;
        return push.Length() > strongest ? Vector3.Normalize(push) * strongest : push;
    }

    /// <summary>The further away the goal, the faster it wants to go.</summary>
    Vector3 PushToGoal(Bird bird, Vector3 goal)
    {
        var toGoal = goal - bird.Position;
        float wantedSpeed = speed * bird.Haste * Math.Clamp(0.55f + toGoal.Length() * 0.11f, 0.75f, 1.35f);
        // The tiny extra keeps Normalize from dividing by zero when the bird is exactly on its goal.
        var direction = Vector3.Normalize(toGoal + new Vector3(1e-4f, 0, 0));
        return (direction * wantedSpeed - bird.Velocity) * 1.15f;
    }

    Vector3 AddNeighbors(Bird bird, Vector3 push)
    {
        float personalSpace = bird.Species.Flight.Spacing * 0.75f;
        float sight = bird.Species.Flight.Spacing * 2.6f;
        var apart = Vector3.Zero;
        var velocities = Vector3.Zero;
        var positions = Vector3.Zero;
        int neighbors = 0;
        foreach (var other in birds)
        {
            if (ReferenceEquals(other, bird) || other.Mode is not (BirdMode.Fly or BirdMode.Launch)) continue;
            var away = bird.Position - other.Position;
            float squared = away.LengthSquared();
            if (squared > sight * sight) continue;      // comparing squares saves a square root for most pairs

            float distance = MathF.Sqrt(squared) + 1e-4f;
            if (distance < personalSpace) apart += away / distance * (1 - distance / personalSpace);
            velocities += other.Velocity;
            positions += other.Position;
            neighbors++;
        }

        push += apart * speed * 3.2f;
        if (neighbors == 0 || _isLine) return push;
        var matchDirection = (velocities / neighbors - bird.Velocity) * 0.9f;
        var stayTogether = (positions / neighbors - bird.Position) * 0.45f;
        return push + (matchDirection + stayTogether);
    }

    /// <summary>A little personality: everyone drifts about in a slightly different way.</summary>
    Vector3 Whim(Bird bird, float time)
    {
        float t = time * 1.3f + bird.Character;
        var direction = new Vector3(MathF.Sin(t), MathF.Sin(t * 1.31f + 1) * 0.6f, MathF.Cos(t * 0.87f));
        return direction * speed * (_isLine ? 0.04f : 0.16f);
    }

    /// <summary>Looks at where the bird will be in a moment, and pushes it out of anything that is there.</summary>
    Vector3 AddObstacles(Bird bird, Vector3 push)
    {
        var margin = new Vector3(ObstacleMargin);
        foreach (var obstacle in stage.Obstacles)
        {
            // Dividing by the radii squeezes the ellipsoid into a ball of radius 1, where "inside" is a simple test.
            var radii = obstacle.Radii + margin;
            var inside = (bird.Position + bird.Velocity * LookAhead - obstacle.Center) / radii;
            float distance = inside.Length();
            if (distance >= 1) continue;
            var outward = Vector3.Normalize(inside / radii + new Vector3(0, 0.02f, 0));
            push += outward * (1 - distance + 0.15f) * speed * 7;
        }
        return push;
    }
}
