using System.Numerics;
using Birds3D.Flocking;

namespace Birds3D.Engine;

/// <summary>
/// Watches the flock, and shakes the tree: where a bird takes off from a perch that <see cref="Perch.Sheds"/>, a
/// handful of petals comes loose, and a few more where one lands. When forty leave at once, that makes a cloud.
/// </summary>
sealed class LeafShower : IDisposable
{
    const int MostLeaves = 1500;

    readonly LooseLeaves _style;
    readonly Flock _flock;
    readonly Flutter _leaves;
    readonly BirdMode[] _before;            // what each bird was doing in the last frame

    public LeafShower(Stage stage, LooseLeaves style, Flock flock)
    {
        _style = style;
        _flock = flock;
        _leaves = new Flutter(stage, style, MostLeaves, new Random(flock.Birds.Count));
        _before = [.. flock.Birds.Select(bird => bird.Mode)];
    }

    public void Update(float dt)
    {
        for (int i = 0; i < _before.Length; i++)
        {
            var bird = _flock.Birds[i];
            var before = _before[i];
            _before[i] = bird.Mode;
            if (before == bird.Mode || !bird.Perch.Sheds) continue;
            if (bird.Mode == BirdMode.Launch)
                _leaves.Throw(bird.Position, _style.PerTakeOff, spread: 0.7f, bird.Velocity * 0.7f, scatter: 2.6f);
            else if (bird.Mode == BirdMode.Perched)
                _leaves.Throw(bird.Position, _style.PerTakeOff / 4, spread: 0.3f, default, scatter: 0.8f);
        }
        _leaves.Update(dt);
    }

    public void Draw(Renderer renderer) => _leaves.Draw(renderer);

    public void Dispose() => _leaves.Dispose();
}
