using System.Numerics;
using Birds3D.Cameos.Tea;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos.Reunion;

/// <summary>The tortoise has brought its own. One never knows what they put into it at these stalls.</summary>
sealed class TortoiseWithTea(Occasion occasion, Vector3 from, Vector3 to) : Guest(occasion)
{
    const float Speed = 0.34f;              // meters per second; there is ice about

    readonly Route _way = new([from, to]);
    TeaCarrier? _tortoise;
    float _time;

    public override Vector3 Position => (_tortoise?.Spot ?? from) + new Vector3(0, 0.5f, 0);

    public override void Start(Stage stage, Random rng) =>
        _tortoise = new TeaCarrier(stage, _way, new Random(rng.Next()));

    protected override IEnumerator<Beat> Play()
    {
        if (_tortoise is not { } tortoise) yield break;
        yield return tortoise.Extend(neck: 0.7f, seconds: 0.1f);
        yield return tortoise.WalkTo(_way.Length, Speed);
        yield return Beats.Wait(0.8f);
        OwnBusiness = Occasion.Viewer;
        yield return tortoise.Extend(neck: 1, seconds: 1.5f);
        while (true)
        {
            yield return tortoise.Blink(0.3f);
            yield return Beats.Wait(4);
        }
    }

    protected override void Live(float dt)
    {
        if (_tortoise is not { } tortoise) return;
        tortoise.Target = Focus;
        tortoise.Update(dt);
        _time += dt;
        tortoise.Service.Update(push: 5 * tortoise.WalkShare * MathF.Sin(_time * 9), dt);
    }

    public override void Draw(Renderer renderer) => _tortoise?.Draw(renderer);

    public override void Dispose() => _tortoise?.Dispose();
}
