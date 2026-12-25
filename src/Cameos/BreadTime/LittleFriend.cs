using System.Numerics;
using Birds3D.Cameos.People;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Species;
using Birds3D.Species.Families;
using Raylib_cs;

namespace Birds3D.Cameos.BreadTime;

/// <summary>
/// The smallest pigeon in town. It goes wherever the old lady goes, on foot, two steps behind her, and wears what was
/// left over when her scarf was finished.
/// </summary>
public sealed class LittleFriend(Stage stage, Random rng)
    : SoloWalker(stage, Small, rng, InTown, TopSpeed), IDisposable
{
    const float TopSpeed = 1.4f;            // meters per second; short legs, but a lot of them
    const float InTown = 0.49f;             // the size of the pigeons in Frankfurt; it does not grow on its travels

    static readonly BirdSpecies Small = Pigeons.WhitePigeon with
    {
        Name = "Little friend",
        Scale = Pigeons.WhitePigeon.Scale * 0.7f,
        Plumage = Pigeons.WhitePigeon.Plumage with
        {
            Body = (_, _) => Paint.Hex(0xF0EEE8),
            Head = _ => Paint.Hex(0xF4F2EC),
            Wing = (_, chord) => chord > 0.9f ? Paint.Hex(0xD9D6CE) : Paint.Hex(0xF0EEE8),
        },
    };

    static readonly MeshBuilder ScarfShape = KnitScarf();

    const float ShowsItFor = 0.9f;          // seconds until the piece in its bill is gone
    const float SwallowTime = 0.3f;         // seconds, the last of those

    Mesh? _scarf;
    float _breadLeft;                       // seconds

    /// <summary>Takes a piece in its bill, lets everybody see it, and swallows it.</summary>
    public void TakeBread() => _breadLeft = ShowsItFor;

    /// <summary>In body lengths, around the neck of a bird that stands.</summary>
    static MeshBuilder KnitScarf()
    {
        var mesh = new MeshBuilder();
        var look = PersonLook.Grandmother;
        // The neck of a pigeon comes out of its body at a slant.
        var slant = Matrix4x4.CreateRotationX(0.45f) * Matrix4x4.CreateTranslation(0, 0.375f, 0.265f);
        mesh.At(slant, () => WoollyScarf.Add(mesh, default, radius: 0.135f, thickness: 0.062f,
            look.Scarf, look.ScarfStripe, ends: 0.9f));
        return mesh;
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        _breadLeft = MathF.Max(0, _breadLeft - dt);
    }

    public override void Draw(Renderer renderer)
    {
        base.Draw(renderer);
        if (!IsHere) return;
        // A pigeon pushes its head forward with every step (see Gait), and half of that arrives at the neck.
        var withNeck = Matrix4x4.CreateTranslation(0, 0, Bird.Gait.Nod * 0.5f);
        renderer.Draw(_scarf ??= ScarfShape.Upload(), withNeck * Bird.Transform);
        float bread = Mathematics.SmoothStep(0, SwallowTime, _breadLeft);
        if (bread > 0) BreadCrumbs.DrawBread(renderer, BillTip, Size, size: 1.8f * bread);
    }

    public void Dispose()
    {
        if (_scarf is { } scarf) Raylib.UnloadMesh(scarf);
        _scarf = null;
    }
}
