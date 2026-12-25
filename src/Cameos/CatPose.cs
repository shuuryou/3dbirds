namespace Birds3D.Cameos;

/// <summary>The repertoire of a cat, see <see cref="AnimalPose"/>.</summary>
public static class CatPose
{
    /// <summary>Out for a stroll, tail loosely behind.</summary>
    public static readonly AnimalPose Walk = new()
    {
        HipHeight = 0.47f,
        ShoulderHeight = 0.45f,
        Length = 0.58f,
        HeadForward = 0.23f,
        HeadUp = 0.13f,
        HeadPitch = 0.12f,
        HeelUp = 1,
        StepLength = 0.76f,
        TailRise = -0.35f,
        TailCurl = 0.30f,
        EyesOpen = 0.8f,
    };

    /// <summary>Was that a bird?</summary>
    public static readonly AnimalPose Alert = Walk with
    {
        HeadForward = 0.19f,
        HeadUp = 0.21f,
        HeadPitch = 0,
        StepLength = 0,
        TailRise = -0.6f,
        TailCurl = 0.12f,
        EyesOpen = 1,
    };

    /// <summary>As flat as a cat can be. The elbows stick out above the back.</summary>
    public static readonly AnimalPose Stalk = new()
    {
        HipHeight = 0.30f,
        ShoulderHeight = 0.25f,
        Length = 0.66f,
        Arch = -0.02f,
        HeadForward = 0.31f,
        HeadUp = 0.03f,
        HeelUp = 0.8f,
        StepLength = 0.46f,
        TailRise = -0.30f,
        TailCurl = 0.06f,
        EarsBack = 0.15f,
        EyesOpen = 1,
    };

    /// <summary>A loaded spring, hindquarters up.</summary>
    public static readonly AnimalPose Coiled = Stalk with
    {
        HipHeight = 0.37f,
        ShoulderHeight = 0.20f,
        Length = 0.54f,
        HeadForward = 0.27f,
        HindPawForward = 0.08f,
        FrontPawForward = 0.06f,
        StepLength = 0,
        TailRise = -0.05f,
        TailCurl = -0.04f,
    };

    public static readonly AnimalPose Leap = new()
    {
        HipHeight = 0.42f,
        ShoulderHeight = 0.50f,
        Length = 0.74f,
        Arch = 0.02f,
        HeadForward = 0.27f,
        HeadUp = 0.07f,
        HindPawForward = -0.34f,
        HindPawLift = 0.16f,
        FrontPawForward = 0.32f,
        FrontPawLift = 0.34f,
        HeelUp = 1,
        TailRise = 0.25f,
        EarsBack = 0.5f,
        EyesOpen = 1,
    };

    /// <summary>Both front paws on the bird. There is no bird.</summary>
    public static readonly AnimalPose Pounce = new()
    {
        HipHeight = 0.46f,
        ShoulderHeight = 0.33f,
        Length = 0.52f,
        Arch = 0.05f,
        HeadForward = 0.22f,
        HeadUp = 0.05f,
        HeadPitch = 0.85f,
        FrontPawForward = 0.20f,
        HeelUp = 1,
        TailRise = 0.55f,
        TailCurl = 0.10f,
        EyesOpen = 1,
    };

    public static readonly AnimalPose Sit = new()
    {
        HipHeight = 0.17f,
        ShoulderHeight = 0.47f,
        Length = 0.26f,
        Arch = 0.03f,
        HeadForward = 0.10f,
        HeadUp = 0.21f,
        HindPawForward = 0.17f,
        FrontPawForward = 0.03f,
        TailRise = -0.55f,
        TailCurl = 0.20f,
        TailTurn = 0.55f,
        EyesOpen = 0.8f,
    };

    /// <summary>Bent over a raised paw, eyes closed with contentment.</summary>
    public static readonly AnimalPose Wash = Sit with
    {
        ShoulderHeight = 0.45f,
        HeadForward = 0.16f,
        HeadUp = 0.16f,
        HeadPitch = 0.35f,
        EyesOpen = 0.12f,
    };

    /// <summary>Leaving with its tail straight up: everything went according to plan.</summary>
    public static readonly AnimalPose Stroll = Walk with
    {
        HeadUp = 0.18f,
        HeadForward = 0.20f,
        HeadPitch = -0.05f,
        TailRise = 1.35f,
        TailCurl = 0.10f,
    };
}
