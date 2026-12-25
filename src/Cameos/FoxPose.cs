namespace Birds3D.Cameos;

/// <summary>The repertoire of a fox, see <see cref="AnimalPose"/>.</summary>
public static class FoxPose
{
    /// <summary>Going somewhere, tail straight out behind.</summary>
    public static readonly AnimalPose Trot = new()
    {
        HipHeight = 0.55f,
        ShoulderHeight = 0.54f,
        Length = 0.56f,
        HeadForward = 0.26f,
        HeadUp = 0.17f,
        HeadPitch = 0.12f,
        HeelUp = 1,
        StepLength = 0.98f,
        TailRise = -0.16f,
        TailCurl = 0.03f,
        EyesOpen = 0.85f,
    };

    public static readonly AnimalPose Stand = Trot with
    {
        HeadForward = 0.19f,
        HeadUp = 0.26f,
        HeadPitch = 0,
        StepLength = 0,
        TailRise = -0.75f,
        TailCurl = 0.10f,
        EyesOpen = 1,
    };

    /// <summary>Something is walking about down there, under half a meter of snow.</summary>
    public static readonly AnimalPose Listen = Stand with
    {
        HeadForward = 0.28f,
        HeadUp = 0.17f,
        HeadPitch = 0.42f,
        EarsBack = -0.25f,
        TailRise = -0.45f,
    };

    public static readonly AnimalPose Creep = Listen with
    {
        HipHeight = 0.48f,
        ShoulderHeight = 0.45f,
        HeadUp = 0.10f,
        StepLength = 0.46f,
        TailRise = -0.12f,
        TailCurl = 0.02f,
    };

    /// <summary>All the weight on the hind legs.</summary>
    public static readonly AnimalPose Coiled = Creep with
    {
        HipHeight = 0.33f,
        ShoulderHeight = 0.46f,
        Length = 0.46f,
        HindPawForward = 0.12f,
        FrontPawForward = 0.06f,
        StepLength = 0,
        HeelUp = 0.55f,
        TailRise = -0.05f,
    };

    /// <summary>Straight up, front paws folded against the chest.</summary>
    public static readonly AnimalPose Leap = new()
    {
        HipHeight = 0.50f,
        ShoulderHeight = 0.54f,
        Length = 0.64f,
        Arch = 0.03f,
        HeadForward = 0.27f,
        HeadUp = 0.08f,
        HeadPitch = 0.45f,
        HindPawForward = -0.30f,
        HindPawLift = 0.14f,
        FrontPawForward = 0.14f,
        FrontPawLift = 0.30f,
        HeelUp = 1,
        TailRise = -0.25f,
        TailCurl = -0.06f,
        EyesOpen = 1,
    };

    /// <summary>One straight line from the nose to the tip of the tail.</summary>
    public static readonly AnimalPose Dive = Leap with
    {
        Arch = 0.07f,
        HeadForward = 0.32f,
        HeadUp = -0.02f,
        HeadPitch = 0.15f,
        HindPawForward = -0.22f,
        HindPawLift = 0.08f,
        FrontPawForward = 0.34f,
        FrontPawLift = 0.36f,
        EarsBack = 0.9f,
        TailRise = 0.10f,
        TailCurl = 0.07f,
    };

    /// <summary>
    /// The same from the shoulders forward, but that is under the snow. All that is left of the hunter is a pair of
    /// hind legs in search of the ground.
    /// </summary>
    public static readonly AnimalPose Stuck = Dive with
    {
        HindPawForward = -0.02f,
        HindPawLift = 0.10f,
        StepLength = 0.42f,
        TailRise = 0.35f,
        TailCurl = 0.10f,
    };

    /// <summary>Home, sweeping the snow with its tail.</summary>
    public static readonly AnimalPose Sweep = Trot with
    {
        HeadUp = 0.23f,
        HeadForward = 0.22f,
        HeadPitch = 0,
        TailRise = -0.50f,
        TailCurl = 0.13f,
    };

    /// <summary>Elbows on the snow and tail in the air. To a fox it says: play with me.</summary>
    public static readonly AnimalPose PlayBow = Stand with
    {
        HipHeight = 0.56f,
        ShoulderHeight = 0.25f,
        Length = 0.58f,
        HeadForward = 0.24f,
        HeadUp = 0.17f,
        HeadPitch = -0.15f,
        FrontPawForward = 0.26f,
        HindPawForward = -0.04f,
        TailRise = 0.55f,
        TailCurl = 0.12f,
    };
}
