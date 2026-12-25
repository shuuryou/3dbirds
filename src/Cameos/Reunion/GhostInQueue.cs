using System.Numerics;
using Birds3D.Cameos.Ghost;
using Birds3D.Engine;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The ghost comes up through the snow behind the old lady and joins the queue. Nobody is frightened. It has stopped
/// minding: in a queue one is at least noticed.
/// </summary>
/// <param name="ahead">What everybody in this queue is waiting for.</param>
sealed class GhostInQueue(Occasion occasion, Vector3 spot, Vector3 ahead) : Guest(occasion)
{
    readonly GhostActor _ghost = new(occasion.Stage);
    bool _isComing;

    public override Vector3 Position => _ghost.Position;

    protected override IEnumerator<Beat> Play()
    {
        _ghost.Appear(spot);
        OwnBusiness = ahead;
        yield return Beats.Wait(12);
        _isComing = true;
        yield return _ghost.Rise(2.6f, to: 0);
        // One last time, out of habit.
        OwnBusiness = Occasion.Viewer;
        yield return _ghost.Hold(0.9f, GhostPose.Inhale);
        yield return _ghost.Hold(1.1f, GhostPose.Boo, rate: 9);
        yield return _ghost.Hold(1.3f, GhostPose.Deflated, rate: 3);
        OwnBusiness = ahead;
        while (true)
        {
            // Now and then it looks past the old lady to see how far they have got.
            yield return _ghost.Hold(3, GhostPose.Attentive);
            yield return _ghost.Hold(2.2f, GhostPose.Float);
        }
    }

    protected override void Live(float dt)
    {
        if (!_isComing) return;
        if (Focus is { } point) _ghost.LookAt(point);
        _ghost.Update(dt);
    }

    public override void Draw(Renderer renderer)
    {
        if (_isComing) _ghost.Draw(renderer);
    }

    public override void DrawTransparent(Renderer renderer)
    {
        if (_isComing) _ghost.DrawTransparent(renderer);
    }

    public override void Dispose() => _ghost.Dispose();
}
