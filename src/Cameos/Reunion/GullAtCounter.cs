using System.Numerics;
using Birds3D.Cameos.Honeymoon;
using Birds3D.Engine;
using Birds3D.Species;
using Birds3D.Species.Families;
using Raylib_cs;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// There is not much work for a gondolier in winter, so the gull sells hot drinks. The hat is the same one.
/// </summary>
sealed class GullAtCounter : IDisposable
{
    /// <summary>As in the gondola, but with its wings at rest: serving is done with the bill.</summary>
    static readonly BirdSpecies Seller = GullGondolier.Body with
    {
        Shape = GullGondolier.Body.Shape with { WingLength = Gulls.YellowLeggedGull.Shape.WingLength },
    };

    Mesh? _hat;
    float _headYaw;
    float _bow;

    /// <summary>Radians to the left; 0 looks straight over the counter.</summary>
    public float HeadYawGoal { get; set; }

    /// <summary>Radians forward: to look at a coin, or to push something across the counter.</summary>
    public float BowGoal { get; set; }

    public void Update(float dt)
    {
        _headYaw = Mathematics.EaseToward(_headYaw, HeadYawGoal, rate: 6, dt);
        _bow = Mathematics.EaseToward(_bow, BowGoal, rate: 7, dt);
    }

    /// <param name="feet">Where it stands, facing +Z.</param>
    public void Draw(Renderer renderer, Matrix4x4 feet)
    {
        float hips = Seller.Shape.LegLength;
        // The order matters: from the feet up to the middle of the body, turn there, then to its size and its place.
        var place = Matrix4x4.CreateRotationX(_bow)
            * Matrix4x4.CreateTranslation(0, hips, 0)
            * Matrix4x4.CreateScale(Seller.Scale)
            * feet;
        renderer.DrawBird(Seller, place, pose: new Vector4(0, 0, _headYaw, 0), wingRig: default);
        var onHead = Matrix4x4.CreateRotationX(-0.12f)
            * Matrix4x4.CreateRotationY(_headYaw)
            * Matrix4x4.CreateTranslation(GullGondolier.HatPlace);
        renderer.Draw(_hat ??= StrawHat.Build().Upload(), onHead * place);
    }

    public void Dispose()
    {
        if (_hat is { } hat) Raylib.UnloadMesh(hat);
        _hat = null;
    }
}
