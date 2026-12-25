using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>
/// One flight from side to side. An invisible leader travels along the route, and every bird aims for its own place
/// around or behind that leader. Distances in meters, times in seconds.
/// </summary>
/// <param name="audience">Where somebody is watching from close by. The birds slow down as they pass.</param>
public sealed class Crossing(Route route, Formation formation, float speed, Vector3? audience = null)
{
    const float SlowestPass = 0.42f;        // compared with the speed of the flock
    const float NearAudience = 7;
    const float FarFromAudience = 17;

    float _leaderDistance;                  // how far the leader has come along the route
    bool _leaderArrived;

    public Route Route => route;

    /// <summary>A promise that nobody is ever left circling: after this long in the air a bird lands anyway.</summary>
    public float MaxAirTime => route.Length / speed * 1.8f + 25;

    public void MoveLeader(List<Bird> birds, float elapsed, float dt)
    {
        if (_leaderArrived) return;
        int flying = 0;
        int lastPlace = 0;
        var sum = Vector3.Zero;
        foreach (var bird in birds)
        {
            lastPlace = Math.Max(lastPlace, bird.PlaceInLine);
            if (bird.Mode is not BirdMode.Fly) continue;
            flying++;
            sum += bird.Position;
        }
        if (flying == 0) return;

        float pace = 1;
        if (formation == Formation.Cloud)
        {
            // Give the slow starters a moment, then wait whenever the flock falls behind.
            bool isGathering = _leaderDistance == 0 && flying < birds.Count * 0.3f && elapsed < 3;
            if (isGathering) return;
            float lead = Vector3.Distance(sum / flying, route.PointAt(_leaderDistance));
            pace = Math.Clamp(1.35f - lead / 11f, 0.35f, 1.12f);
        }
        pace *= HasteAt(route.PointAt(_leaderDistance));
        _leaderDistance += speed * pace * dt;

        // In a line the leader flies on past the end, until the last bird has had its turn. Counting birds would not
        // do: those who visit the camera are missing here, but have left their places in the line empty.
        float lineLength = BehindLeader(lastPlace + 1, birds[0].Species.Flight.Spacing);
        if (_leaderDistance > route.Length + lineLength) _leaderArrived = true;
    }

    /// <summary>How fast to fly at this place, compared with the speed of the flock.</summary>
    public float HasteAt(Vector3 place) => audience is { } eye
        ? float.Lerp(SlowestPass, 1, Mathematics.SmoothStep(NearAudience, FarFromAudience, Vector3.Distance(place, eye)))
        : 1;

    /// <summary>
    /// How far behind the leader the bird with this number flies, in meters. In a V they go two by two, and not quite
    /// as far apart, because nobody is straight behind anybody.
    /// </summary>
    public float BehindLeader(int placeInLine, float spacing) => formation switch
    {
        Formation.Line => placeInLine * spacing,
        Formation.Vee => RowInVee(placeInLine) * spacing * 0.72f,
        _ => 0,
    };

    static int RowInVee(int placeInLine) => (placeInLine + 1) / 2;

    /// <summary>
    /// The point a bird should aim for now, and whether its place in the flock has reached the other side.
    /// </summary>
    public (Vector3 Goal, bool HasArrived) GoalFor(Bird bird, float time) => formation switch
    {
        Formation.Line => GoalInLine(bird),
        Formation.Vee => GoalInVee(bird),
        _ => GoalInCloud(bird, time),
    };

    /// <summary>
    /// Behind the wingtips of a large bird the air goes up, and whoever flies there gets a part of the climb for free.
    /// So everybody flies behind and beside the one ahead, on the left or on the right, and that is all a V is. Only
    /// the leader pays the full price.
    /// </summary>
    (Vector3 Goal, bool HasArrived) GoalInVee(Bird bird)
    {
        float spacing = bird.Species.Flight.Spacing;
        float place = _leaderDistance - BehindLeader(bird.PlaceInLine, spacing);
        float ahead = MathF.Max(place, 6) + 2.5f;
        var here = route.PointAt(ahead);
        // Past the end every point is the same point, and that has no direction: for latecomers the last piece counts.
        float along = MathF.Min(ahead, route.Length);
        var direction = Vector3.Normalize((route.PointAt(along + 1) - route.PointAt(along - 3)) with { Y = 0 });
        int side = bird.PlaceInLine % 2 == 0 ? 1 : -1;
        var aside = new Vector3(-direction.Z, 0, direction.X) * (side * RowInVee(bird.PlaceInLine) * spacing * 0.42f);
        // We see it almost from the side, and a flat V would look like a line. So the arm that is nearer to us flies
        // a little higher; real geese are not that tidy either.
        float height = 0.6f + aside.Z * 0.28f + 0.2f * MathF.Sin(place * 0.2f);
        return (here + aside + new Vector3(0, height, 0), place >= route.Length - 6);
    }

    (Vector3 Goal, bool HasArrived) GoalInLine(Bird bird)
    {
        float place = _leaderDistance - bird.PlaceInLine * bird.Species.Flight.Spacing;
        // A slow wave runs down the line, as if they all flap over the same bump in the air.
        float wave = MathF.Sin(place * 0.16f) * 0.35f;
        // Each bird sits slightly to the side of the one ahead, in the clean air off its wingtip.
        float sideways = bird.PlaceInLine * 0.22f - 1;
        var goal = route.PointAt(MathF.Max(place, 6f) + 2.5f) + new Vector3(0, wave + 0.6f, sideways);
        return (goal, place >= route.Length - 6);
    }

    (Vector3 Goal, bool HasArrived) GoalInCloud(Bird bird, float time)
    {
        if (bird.Partner is { } partner)
        {
            // Wingtip to wingtip, and just behind.
            float apart = bird.Species.Flight.Spacing * 0.75f;
            var besidePartner = new Vector3(-0.35f, 0.25f, 1) * apart;
            var (goal, hasArrived) = GoalInCloud(partner, time);
            return (goal + besidePartner, hasArrived);
        }

        // The places in the cloud turn slowly around the middle, so nobody stays at the edge.
        float angle = time * 0.25f + bird.Character;
        var place = bird.PlaceInCloud;
        var turned = new Vector3(
            place.X * MathF.Cos(angle) - place.Z * MathF.Sin(angle),
            place.Y,
            place.X * MathF.Sin(angle) + place.Z * MathF.Cos(angle));
        bool isNearEnd = _leaderDistance > route.Length - 14;
        float width = isNearEnd ? 0.5f : 1;
        return (route.PointAt(_leaderDistance + 3) + turned * width, _leaderArrived);
    }
}
