using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos;

/// <summary>
/// What becomes of the snow that a <see cref="DivingFox"/> sweeps up with its tail on the first of April. That depends
/// on the sky of the scene: under northern lights it is <see cref="FoxFire"/>, by day <see cref="DiamondDust"/>, and on
/// any other night <see cref="Kitsunebi"/>.
/// </summary>
interface ITailMagic : IDisposable
{
    /// <summary>What everybody looks at once the fox is gone.</summary>
    Vector3 Wonder { get; }

    /// <summary>The first sweep, at this place on the ground.</summary>
    void Begin(Vector3 place);

    /// <summary>Called every frame with the place where the fox is.</summary>
    void Follow(Vector3 fox);

    /// <summary>Called every frame when the fox has gone.</summary>
    /// <param name="direction">The way it went: -1 is left, 1 is right.</param>
    void SpreadOut(float direction);

    /// <summary>From here on it dies down.</summary>
    void End();

    void ThrowSpark(Vector3 from, Vector3 velocity);
    void Update(float dt);
    void Draw(Renderer renderer);

    /// <summary>For light in the air, see <see cref="Cameo.DrawTransparent"/>.</summary>
    void DrawTransparent(Renderer renderer) { }

    /// <summary>Ask at the last moment: in some scenes the sun may have gone down since the fox set out.</summary>
    static ITailMagic For(Stage stage, Random rng)
    {
        if (stage.Look.Aurora != null) return new FoxFire(stage, rng);
        bool isNight = stage.DayCycle is { IsSunUp: false };
        return isNight ? new Kitsunebi(stage, rng) : new DiamondDust(stage, rng);
    }
}
