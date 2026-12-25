namespace Birds3D.Cameos;

/// <summary>What a warthog can do, and in the second half what it cannot. See <see cref="AnimalPose"/>.</summary>
public static class WarthogPose
{
    const float Antenna = 1.45f;            // radians above level; a running warthog carries its tail like one

    public static readonly AnimalPose Stand = new()
    {
        HipHeight = 0.52f,
        ShoulderHeight = 0.55f,
        Length = 0.60f,
        Arch = 0.02f,
        HeadForward = 0.27f,
        HeadUp = 0.04f,
        HeadPitch = 0.45f,
        HeelUp = 1,
        TailRise = -1.2f,
        TailCurl = -0.04f,
        EyesOpen = 0.85f,
    };

    public static readonly AnimalPose Trot = Stand with
    {
        HeadUp = 0.10f,
        HeadPitch = 0.30f,
        StepLength = 0.72f,
        TailRise = Antenna,
        TailCurl = 0,
    };

    /// <summary>Something pink is going on over there.</summary>
    public static readonly AnimalPose Curious = Stand with
    {
        HeadUp = 0.17f,
        HeadForward = 0.25f,
        HeadPitch = 0.05f,
        TailRise = 0.5f,
        EyesOpen = 1.05f,
    };

    /// <summary>Chin up, chest out, tail up, short steps.</summary>
    public static readonly AnimalPose Parade = Stand with
    {
        ShoulderHeight = 0.575f,
        HeadUp = 0.21f,
        HeadForward = 0.24f,
        HeadPitch = -0.05f,
        StepLength = 0.34f,
        TailRise = Antenna,
        TailCurl = 0,
        EyesOpen = 1,
    };

    public static readonly AnimalPose Attention = Parade with { StepLength = 0 };

    /// <summary>How many of these are there?</summary>
    public static readonly AnimalPose CountLegs = Stand with
    {
        HeadUp = -0.06f,
        HeadForward = 0.25f,
        HeadPitch = 1.15f,
        TailRise = Antenna,
        EyesOpen = 1.05f,
    };

    /// <summary>
    /// Upright on the hind legs, the front ones folded before the chest. One hind leg is taken away by the story.
    /// </summary>
    public static readonly AnimalPose OnOneLeg = new()
    {
        HipHeight = 0.55f,
        ShoulderHeight = 0.97f,
        Length = 0.40f,
        Arch = 0,
        HeadForward = 0.20f,
        HeadUp = 0.20f,
        HeadPitch = 0.05f,
        HindPawForward = 0.10f,
        FrontPawForward = 0.20f,
        FrontPawLift = 0.68f,
        HeelUp = 1,
        TailRise = 0.95f,
        TailCurl = 0.10f,
        EyesOpen = 1.2f,
    };

    /// <summary>On its bottom in the water.</summary>
    public static readonly AnimalPose Sit = Stand with
    {
        HipHeight = 0.24f,
        ShoulderHeight = 0.53f,
        Length = 0.47f,
        HeadUp = 0.17f,
        HeadForward = 0.21f,
        HeadPitch = 0.10f,
        HindPawForward = 0.26f,
        HeelUp = 0,
        TailRise = 0.3f,
    };
}
