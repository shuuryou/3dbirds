using System.Numerics;

namespace Birds3D.Flocking;

/// <summary>Knows every perch on both sides and who has claimed it, so that no two birds share one.</summary>
public sealed class PerchMap(List<Perch> sideA, List<Perch> sideB, Random rng)
{
    const float HopDistance = 2.4f;         // meters, for a small bird

    readonly List<Perch>[] _perches = [sideA, sideB];
    readonly bool[][] _taken = [new bool[sideA.Count], new bool[sideB.Count]];
    readonly bool[][] _closed = [new bool[sideA.Count], new bool[sideB.Count]];

    public Vector3 MiddleOf(int side)
    {
        var sum = Vector3.Zero;
        foreach (var perch in _perches[side])
            sum += perch.Position;
        return sum / _perches[side].Count;
    }

    bool IsFree(int side, int index) => !_taken[side][index] && !_closed[side][index];

    /// <summary>
    /// From now on nobody chooses one of these perches. Whoever has been promised one can still claim it.
    /// </summary>
    public void Close(int side, Range perches) => _closed[side].AsSpan(perches).Fill(true);

    public void Open(int side) => _closed[side].AsSpan().Clear();

    public int CountOutside(int side, Range perches) =>
        _closed[side].Length - perches.GetOffsetAndLength(_closed[side].Length).Length;

    /// <summary>
    /// Picks a free perch: mostly the nearest, with enough chance mixed in that the flock spreads over everything on
    /// offer. There is always one, because a flock is never larger than 85% of the perches.
    /// </summary>
    public int FindFree(int side, Vector3? near)
    {
        int best = -1;
        float bestScore = float.MaxValue;
        for (int i = 0; i < _perches[side].Count; i++)
        {
            if (!IsFree(side, i)) continue;
            float distance = near is { } from ? Vector3.Distance(from, _perches[side][i].Position) : 0;
            float score = distance * 0.35f + rng.NextSingle() * 6;
            if (score >= bestScore) continue;
            bestScore = score;
            best = i;
        }
        return best;
    }

    /// <summary>Any free perch that meets the condition, or null if there is none.</summary>
    public int? FindFreeWhere(int side, Func<Perch, bool> condition)
    {
        // Start at a random place in the list, and take the first that will do.
        int count = _perches[side].Count;
        int start = rng.Next(count);
        for (int i = 0; i < count; i++)
        {
            int index = (start + i) % count;
            if (IsFree(side, index) && condition(_perches[side][index])) return index;
        }
        return null;
    }

    /// <summary>True if another bird floats, or is about to, within some meters of a straight line.</summary>
    public bool IsAnyoneBetween(Bird bird, Vector3 from, Vector3 to, float width)
    {
        var path = (to - from) with { Y = 0 };
        for (int i = 0; i < _perches[bird.Side].Count; i++)
        {
            var perch = _perches[bird.Side][i];
            if (!perch.IsAfloat || !_taken[bird.Side][i] || i == bird.PerchIndex) continue;
            var toOther = (perch.Position - from) with { Y = 0 };
            float along = Math.Clamp(Vector3.Dot(toOther, path) / MathF.Max(path.LengthSquared(), 0.01f), 0, 1);
            if (Vector3.DistanceSquared(toOther, path * along) < width * width) return true;
        }
        return false;
    }

    /// <summary>The nearest free perch within hopping distance, if there is one.</summary>
    public (int Index, float Distance)? FindNeighbor(Bird bird)
    {
        (int Index, float Distance)? best = null;
        float limit = HopDistance * MathF.Max(1, bird.Size);
        for (int i = 0; i < _perches[bird.Side].Count; i++)
        {
            float distance = Vector3.Distance(_perches[bird.Side][i].Position, bird.Perch.Position);
            if (!IsFree(bird.Side, i) || distance >= limit || distance <= 0.3f) continue;
            limit = distance;
            best = (i, distance);
        }
        return best;
    }

    /// <summary>Reserves the perch from this moment, also while the bird is still on its way.</summary>
    public void Claim(Bird bird, int side, int index)
    {
        _taken[side][index] = true;
        bird.Side = side;
        bird.PerchIndex = index;
        bird.Perch = _perches[side][index];
        bird.SittingYaw = ChooseYaw(bird.Perch);
    }

    /// <summary>The place that is reserved for a bird, which may still be sitting somewhere else.</summary>
    public Perch PerchOf(Bird bird) => _perches[bird.Side][bird.PerchIndex];

    /// <summary>Two birds on the same side change reservations. Neither of them moves yet.</summary>
    public static void Swap(Bird one, Bird other) =>
        (one.PerchIndex, other.PerchIndex) = (other.PerchIndex, one.PerchIndex);

    public void Release(Bird bird) => _taken[bird.Side][bird.PerchIndex] = false;

    /// <summary>
    /// Roughly outward if the perch has a clear outside; otherwise anywhere but straight away from us.
    /// </summary>
    float ChooseYaw(Perch perch)
    {
        if (perch.Facing is { } facing) return MathF.Atan2(facing.X, facing.Z) + RandomAngle(0.7f);
        var outward = perch.Outward with { Y = 0 };
        float offCenter = RandomAngle(2.4f);
        bool hasOutside = outward.Length() > 0.3f;
        return hasOutside ? MathF.Atan2(outward.X, outward.Z) + offCenter : RandomAngle(4.5f);
    }

    /// <summary>Somewhere within an arc of this many radians, with 0 in the middle.</summary>
    float RandomAngle(float arc) => (rng.NextSingle() - 0.5f) * arc;
}
