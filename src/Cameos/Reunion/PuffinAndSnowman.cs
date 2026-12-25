using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The puffin still has the little jumper. The snowman has only got a scarf, in this cold. Something ought to be done
/// about that, but not with this jumper.
/// </summary>
sealed class PuffinAndSnowman(Occasion occasion, Vector3 snowman) : Guest(occasion)
{
    ThievingPuffin? _puffin;

    public override Vector3 Position => _puffin?.Position ?? snowman;

    public override void Start(Stage stage, Random rng) => _puffin = new ThievingPuffin(stage, new Random(rng.Next()));

    protected override IEnumerator<Beat> Play()
    {
        if (_puffin is not { } puffin) yield break;
        yield return Beats.Wait(6);
        // Out from behind the snowman, who hides it completely.
        puffin.PutOnJumper();
        puffin.Emerge(At(-0.15f, -0.95f), yaw: 1.2f);
        puffin.Walk(At(1.20f, -0.30f));
        yield return _ => !puffin.IsWalking;
        puffin.Walk(At(1.15f, 0.75f));
        yield return _ => !puffin.IsWalking;
        puffin.Turn(-1.15f);
        var face = snowman + new Vector3(0.1f, 1.85f, 0.3f);
        while (true)
        {
            OwnBusiness = face;
            yield return Beats.Wait(3.4f);
            OwnBusiness = null;
            puffin.Peck();                                      // is this wool? This is wool
            yield return Beats.Wait(1.7f);
            OwnBusiness = Occasion.Viewer;
            yield return Beats.Wait(1.9f);
        }
    }

    Vector3 At(float right, float nearer) => Occasion.Stage.OnGround(snowman.X + right, snowman.Z + nearer);

    protected override void Live(float dt)
    {
        if (_puffin is not { IsHere: true } puffin) return;
        if (!puffin.IsWalking && Focus is { } point) puffin.LookAt(point);
        puffin.Update(dt);
    }

    public override void Draw(Renderer renderer) => _puffin?.Draw(renderer);

    public override void Dispose() => _puffin?.Dispose();
}
