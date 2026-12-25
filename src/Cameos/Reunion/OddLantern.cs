using System.Numerics;
using Birds3D.Cameos.Shapeshifter;
using Birds3D.Flocking;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// Three lanterns made of snowballs, and between them one of stone, from a temple garden in Japan. It has been standing
/// there all the time. One must admit that it tries.
/// </summary>
sealed class OddLantern(Occasion occasion, Vector3 spot, Vector3 better)
    : AnimalGuest(new LanternDisguise(), Trickster.Size, occasion)
{
    bool _isItsTurn;

    public override bool IsAlwaysThere => true;

    public override void Enter(Flock flock) => _isItsTurn = true;

    protected override IEnumerator<Beat> Play()
    {
        Spot = spot;
        yield return Stay(0.1f, TanukiPose.StoneCold);
        yield return _ => _isItsTurn;
        yield return Stay(12, TanukiPose.StoneCold);
        yield return Stay(1.4f, TanukiPose.Peeping);

        // The view is better one place further on.
        FaceAlong(better - spot);
        yield return Go(Vector3.Lerp(spot, better, 0.55f), speed: 1.0f, TanukiPose.Sneaking);
        OwnBusiness = Viewer;
        yield return Stay(1.7f, TanukiPose.Caught, rate: 20);
        OwnBusiness = null;
        yield return Stay(0.5f, TanukiPose.StoneCold);          // a stone, as you can see
        yield return Stay(1.6f, TanukiPose.Peeping);
        yield return Go(better, speed: 1.3f, TanukiPose.Sneaking);
        YawGoal = 0;
        while (true)
            yield return Occasion.Focus(Spot, null) == null
                ? Stay(0.3f, TanukiPose.StoneCold)
                : Stay(0.3f, TanukiPose.Peeping);
    }
}
