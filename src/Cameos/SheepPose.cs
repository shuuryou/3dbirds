namespace Birds3D.Cameos;

/// <summary>The repertoire of a sheep, see <see cref="AnimalPose"/>. It is not a large one.</summary>
public static class SheepPose
{
    public static readonly AnimalPose Stand = new()
    {
        HipHeight = 0.575f,
        ShoulderHeight = 0.565f,
        Length = 0.64f,
        Arch = 0.005f,
        HeadForward = 0.235f,
        HeadUp = 0.215f,
        HeadPitch = 0.30f,
        HeelUp = 1,
        TailRise = -1.25f,
        TailCurl = -0.05f,
        EyesOpen = 0.8f,
    };

    public static readonly AnimalPose Walk = Stand with
    {
        HeadForward = 0.275f,
        HeadUp = 0.155f,
        StepLength = 0.62f,
    };

    /// <summary>On the spot: short steps, to turn around.</summary>
    public static readonly AnimalPose Shuffle = Stand with { StepLength = 0.22f };

    /// <summary>Something is not as it was.</summary>
    public static readonly AnimalPose Puzzled = Stand with { HeadUp = 0.25f, HeadForward = 0.205f, EyesOpen = 1.05f };
}
