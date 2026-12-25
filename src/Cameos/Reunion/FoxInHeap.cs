using System.Numerics;

namespace Birds3D.Cameos.Reunion;

/// <summary>The fox hears something under the snow. It is a different snow and the same nothing.</summary>
/// <param name="from">Where it comes in, on the left.</param>
/// <param name="hole">Where the nothing is.</param>
sealed class FoxInHeap(Occasion occasion, Vector3 from, Vector3 hole) : AcrobaticFox
{
    const float LeapLength = 1.9f;          // meters

    Vector3? _ownBusiness;

    public override bool Done => false;

    protected override IEnumerator<Beat> Play()
    {
        Spot = from;
        Hole = Stage?.OnGround(hole.X, hole.Z) ?? hole;
        FaceAlong(hole - from);
        var landing = Hole - Direction * (0.18f * Size);
        var launch = landing - Direction * LeapLength;

        WagTail(swing: 0.03f, beats: 1.3f);
        yield return Go(launch - Direction * 0.3f, speed: 2.4f, FoxPose.Trot);
        WagTail(swing: 0.02f, beats: 0.25f);
        _ownBusiness = Hole;
        yield return Stay(0.9f, FoxPose.Listen);
        yield return TiltHead(0.45f, seconds: 1.0f);
        yield return TiltHead(-0.45f, seconds: 1.0f);
        yield return TiltHead(0, seconds: 0.2f);
        yield return Stay(0.7f, FoxPose.Coiled, rate: 6);
        yield return Dive(Spot, landing);
        _ownBusiness = null;
        WagTail(swing: 0.05f, beats: 1.6f);
        // It stays in there for most of the evening.
        yield return KickAbout(5.5f);
        yield return PullOut(1.1f);
        LetHeapSettle();

        WagTail(swing: 0.03f, beats: 0.4f);
        YawGoal = 0.55f;
        _ownBusiness = Viewer;
        yield return Stay(1.6f, FoxPose.Stand);
        yield return Blink();
        yield return Stay(1.0f, FoxPose.Stand);
        yield return Shake(1.4f);
        _ownBusiness = null;
        while (true)
            yield return Stay(6, FoxPose.Stand);
    }

    public override void Update(float dt)
    {
        LookAt = occasion.Focus(Spot, _ownBusiness);
        base.Update(dt);
    }

    public override void Draw(Engine.Renderer renderer)
    {
        base.Draw(renderer);
        DrawHeap(renderer);
    }
}
