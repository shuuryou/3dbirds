using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Flocking;

/// <summary>
/// Birds on one branch that cannot get close enough to each other. They shuffle sideways until they sit shoulder to
/// shoulder. Then whoever sits at the cold end hops over and squeezes in where it is warm, everybody shuffles again,
/// and so on. In Japan there is a children's game named after it.
/// </summary>
/// <remarks> It works by moving the perch from under the bird, little by little; the bird itself only ever sits on its
/// perch.
/// </remarks>
sealed class Huddle(PerchRow row, Random rng)
{
    const float ElbowRoom = 0.49f;          // from one neighbor to the next, in body lengths: a little too tight
    const float ShuffleSpeed = 1.05f;       // meters per second, at the fastest moment of a little hop
    const float HopsPerSecond = 2.7f;
    const float HopHeight = 0.045f;         // meters
    const float CloseEnough = 0.01f;

    readonly List<Bird> _birds = [];        // from the beginning of the row to its end
    float _middle;                          // meters along the row
    float _untilNextMove = 3;               // seconds
    float _time;

    public PerchRow Row => row;

    public void Join(Bird bird)
    {
        bird.Huddle = this;
        bird.PlaceInRow = row.PlaceOf(bird.Perch.Position);
        int index = _birds.FindIndex(other => other.PlaceInRow > bird.PlaceInRow);
        _birds.Insert(index < 0 ? _birds.Count : index, bird);
        FindMiddle();
    }

    public void Update(float dt)
    {
        _time += dt;
        if (_birds.RemoveAll(HasLeft) > 0) FindMiddle();
        bool isSettled = true;
        for (int i = 0; i < _birds.Count; i++)
            isSettled &= Shuffle(_birds[i], PlaceFor(i), dt);

        if (!isSettled || _birds.Count < 3) return;
        _untilNextMove -= dt;
        if (_untilNextMove > 0) return;
        SqueezeIn(isFromStart: rng.Next(2) == 0);
        _untilNextMove = 0.7f + 2.6f * rng.NextSingle();
    }

    /// <summary>Flown away, or lured to a perch elsewhere by a cameo.</summary>
    bool HasLeft(Bird bird)
    {
        bool isHere = bird.Mode is BirdMode.Perched or BirdMode.Hop && ReferenceEquals(bird.Perch.Row, row);
        if (!isHere) bird.Huddle = null;
        return !isHere;
    }

    /// <summary>They meet where they are on average, so that nobody has to go far.</summary>
    void FindMiddle()
    {
        if (_birds.Count == 0) return;
        float halfWidth = _birds.Sum(bird => bird.Size) * ElbowRoom / 2;
        float middle = _birds.Average(bird => bird.PlaceInRow);
        _middle = halfWidth * 2 < row.Length ? Math.Clamp(middle, halfWidth, row.Length - halfWidth) : row.Length / 2;
    }

    float PlaceFor(int index) =>
        _middle + (index - (_birds.Count - 1) / 2f) * ElbowRoom * _birds[index].Species.Scale * _birds[index].Shrinkage;

    /// <summary>
    /// In small sideways hops, because it holds on to a branch and cannot walk. Answers whether it is where it wants to
    /// be.
    /// </summary>
    bool Shuffle(Bird bird, float goal, float dt)
    {
        if (bird.Mode == BirdMode.Hop) return false;
        float left = goal - bird.PlaceInRow;
        bool isThere = MathF.Abs(left) < CloseEnough;
        // The half of the wave above zero is the hop; the other half is the pause in between.
        float hop = isThere ? 0 : MathF.Max(0, MathF.Sin((_time * HopsPerSecond + bird.Character) * MathF.Tau));
        bird.PlaceInRow += Math.Clamp(left, -ShuffleSpeed * hop * dt, ShuffleSpeed * hop * dt);
        var spot = row.PointAt(bird.PlaceInRow) + new Vector3(0, HopHeight * hop, 0);
        bird.Perch = bird.Perch with { Position = spot };
        return isThere;
    }

    /// <summary>The outermost one leaves its place, and there is suddenly one more in the middle.</summary>
    void SqueezeIn(bool isFromStart)
    {
        var bird = isFromStart ? _birds[0] : _birds[^1];
        if (bird.Mode != BirdMode.Perched || bird.IsUnderOrders) return;
        _birds.Remove(bird);
        int index = (_birds.Count + 1) / 2;
        _birds.Insert(index, bird);

        bird.PlaceInRow = PlaceFor(index);
        bird.Perch = bird.Perch with { Position = row.PointAt(bird.PlaceInRow) };
        var leap = new Vector3(0, 2.6f, 0) + (bird.Seat - bird.Position) * 0.9f;
        bird.Curve = new LandingCurve(bird.Position, leap, bird.Seat, new Vector3(0, -1.2f, 0), 0.55f);
        bird.Enter(BirdMode.Hop);
    }
}
