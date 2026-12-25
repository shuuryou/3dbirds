using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using Birds3D.Scenes.Market;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// What all guests of the <see cref="MarketReunion"/> have in common: the square, and now and then something that
/// everybody looks at. Nobody tells them all at once. The news travels over the square like a ripple, so that heads
/// turn one after the other: a crowd in which all heads turn in the same frame is a machine.
/// </summary>
sealed class Occasion(Stage stage, TreeStar star, Carousel carousel)
{
    const float SecondsPerMeter = 0.085f;
    const float SecondsUntilAllLook = 3;

    Vector3? _before;                       // null: everybody minds their own business
    Vector3? _now;
    Vector3 _origin;
    float _since = 100;                     // seconds; long ago

    public Stage Stage { get; } = stage;
    public TreeStar Star { get; } = star;
    public Carousel Carousel { get; } = carousel;
    public Vector3 Viewer => Stage.View.Eye;

    public bool IsEverybodyLooking => _now != null && _since > SecondsUntilAllLook;

    /// <param name="target">What there is to see, or null to carry on as before.</param>
    /// <param name="origin">Where the first one stands who notices.</param>
    public void Look(Vector3? target, Vector3 origin)
    {
        _before = _now;
        _now = target;
        _origin = origin;
        _since = 0;
    }

    public void Update(float dt) => _since += dt;

    /// <summary>What a guest at this spot is looking at right now.</summary>
    public Vector3? Focus(Vector3 spot, Vector3? ownBusiness)
    {
        bool hasHeard = _since > Vector3.Distance(spot, _origin) * SecondsPerMeter;
        return (hasHeard ? _now : _before) ?? ownBusiness;
    }
}
