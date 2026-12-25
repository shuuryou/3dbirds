using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Tools;

/// <summary>Watches one flock step by step and counts what should not happen. Meters and seconds.</summary>
sealed class FlockObserver(SceneRun run)
{
    public const float TimeStep = 1 / 60f;

    const float FastestJump = 24;           // more than this per second looks like teleporting
    const float FastestFlight = 20;
    const float LongestCrossing = 90;
    const float NearestToCamera = 2.2f;     // allow for camera drift of over a meter
    const float InsideShare = 0.75f;        // brushing past the edge of a tree is fine, flying through it is not
    const float MostTimeInside = 0.02f;     // share of the time in the air
    const int MostDetails = 6;              // one bird in trouble makes a mistake in every step

    readonly Flock _flock = run.Flock;
    readonly Stage _stage = run.Stage;
    readonly Vector3[] _previousPositions = [.. run.Flock.Birds.Select(bird => bird.Position)];

    // Mistakes
    int _notANumber;
    int _underGround;
    int _jumps;
    int _tooFast;
    int _sharedPerches;
    int _insideObstacle;
    int _tooNear;

    // For the report
    readonly List<string> _details = [];
    int _steps;
    int _airborne;
    int _crossings;
    float _totalTravelTime;
    float _longestTravelTime;
    float _highest;
    float _widest;
    float _nearest = float.MaxValue;

    /// <summary>Which bird did what, where and when: one line for each of the first few mistakes.</summary>
    public IReadOnlyList<string> Details => _details;

    public void Observe()
    {
        _steps++;
        if (_flock.Traveling) _longestTravelTime = MathF.Max(_longestTravelTime, _flock.TravelTime);
        if (_flock.Crossings != _crossings)
        {
            _crossings = _flock.Crossings;
            _totalTravelTime += _flock.TravelTime;
            int perchesInUse = _flock.Birds.Select(bird => (bird.Side, bird.PerchIndex)).Distinct().Count();
            if (perchesInUse != _flock.Birds.Count) NoteSharedPerches();
        }
        for (int i = 0; i < _flock.Birds.Count; i++)
            ObserveBird(i, ref _previousPositions[i]);
    }

    void ObserveBird(int number, ref Vector3 previousPosition)
    {
        var bird = _flock.Birds[number];
        var position = bird.Position;
        if (!float.IsFinite(position.X + position.Y + position.Z + bird.Rotation.W + bird.Velocity.X))
        {
            _notANumber++;
            Note(number, "is not a number");
            return;
        }
        float moved = Vector3.Distance(position, previousPosition);
        if (moved > FastestJump * TimeStep)
        {
            _jumps++;
            Note(number, $"moved {moved:0.00} m in one step");
        }
        previousPosition = position;
        if (bird.Mode == BirdMode.Perched) return;

        _airborne++;
        _highest = MathF.Max(_highest, position.Y);
        _widest = MathF.Max(_widest, MathF.Abs(position.X));
        float toCamera = Vector3.Distance(position, _stage.View.Eye);
        _nearest = MathF.Min(_nearest, toCamera);
        if (toCamera < NearestToCamera)
        {
            _tooNear++;
            Note(number, $"is {toCamera:0.0} m from the camera");
        }
        if (position.Y < _stage.Ground(position.X, position.Z) - 0.02f)
        {
            _underGround++;
            Note(number, "is under the ground");
        }
        if (bird.Velocity.Length() > FastestFlight)
        {
            _tooFast++;
            Note(number, $"flies at {bird.Velocity.Length():0.0} m/s");
        }
        if (bird.Mode == BirdMode.Fly && _stage.Obstacles.Any(obstacle => IsInside(position, obstacle)))
            _insideObstacle++;
    }

    void Note(int number, string mistake)
    {
        if (_details.Count >= MostDetails) return;
        var bird = _flock.Birds[number];
        string cameo = run.IsCameoRunning ? ", cameo running" : "";
        _details.Add($"after {_steps * TimeStep:0.0}s bird {number} ({bird.Species.Name}) {mistake}, at "
            + $"{bird.Position:0.0}, {bird.Mode} on side {bird.Side}{cameo}");
    }

    void NoteSharedPerches()
    {
        _sharedPerches++;
        var shared = _flock.Birds.GroupBy(bird => (bird.Side, bird.PerchIndex)).First(group => group.Count() > 1);
        Note(_flock.Birds.IndexOf(shared.Last()), $"shares perch {shared.Key.PerchIndex} with another");
    }

    static bool IsInside(Vector3 position, Obstacle obstacle) =>
        ((position - obstacle.Center) / (obstacle.Radii * InsideShare)).Length() < 1;

    /// <summary>At least one crossing per minute, and none of the mistakes.</summary>
    public bool IsGood(int minutes)
    {
        int mistakes = _notANumber + _underGround + _jumps + _tooFast + _sharedPerches + _tooNear;
        return mistakes == 0
            && _longestTravelTime <= LongestCrossing
            && _flock.Crossings >= minutes
            && _insideObstacle <= _airborne * MostTimeInside;
    }

    /// <summary>All birds occupy distinct perches on the current side.</summary>
    public bool IsEveryoneHome()
    {
        bool isSeated = _flock.Birds.All(bird =>
            bird.Mode is BirdMode.Perched or BirdMode.Hop && bird.Side == _flock.Side);
        int perchesInUse = _flock.Birds.Select(bird => bird.PerchIndex).Distinct().Count();
        return !_flock.Traveling && isSeated && perchesInUse == _flock.Birds.Count;
    }

    public string Summary()
    {
        float averageTime = _totalTravelTime / Math.Max(1, _flock.Crossings);
        string nearest = _airborne == 0 ? "n/a" : _nearest.ToString("0.0");
        double inside = 100.0 * _insideObstacle / Math.Max(1, _airborne);
        return $"{_flock.Crossings,3} crossings, avg {averageTime:0}s max {_longestTravelTime:0}s, "
            + $"top {_highest:0.0} wide {_widest:0.0} near {nearest}, inside {inside:0.0}%, under {_underGround}, "
            + $"jumps {_jumps}, nan {_notANumber}, shared {_sharedPerches}";
    }
}
