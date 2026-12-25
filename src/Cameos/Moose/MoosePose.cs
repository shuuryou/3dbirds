namespace Birds3D.Cameos.Moose;

/// <summary>A moose has few poses, and all of them are dignified. See <see cref="AnimalPose"/>.</summary>
static class MoosePose
{
    public static readonly AnimalPose Stand = new()
    {
        HipHeight = 1.00f,
        ShoulderHeight = 1.10f,
        Length = 0.74f,
        Arch = -0.01f,
        HeadForward = 0.44f,
        HeadUp = 0.14f,
        HeadPitch = 0.32f,
        HeelUp = 1,
        TailRise = -1.1f,
        TailCurl = -0.05f,
        EyesOpen = 0.8f,
    };

    public static readonly AnimalPose Wade = Stand with { StepLength = 0.95f };

    /// <summary>For paintings, banknotes and the labels of beer bottles.</summary>
    public static readonly AnimalPose Magnificent = Stand with
    {
        ShoulderHeight = 1.13f,
        HeadUp = 0.27f,
        HeadForward = 0.40f,
        HeadPitch = 0.02f,
    };

    /// <summary>Something has landed on it. It would rather not say anything about that.</summary>
    public static readonly AnimalPose Burdened = Stand with { HeadUp = 0.17f, HeadPitch = 0.16f, EyesOpen = 1.1f };

    /// <summary>Head level, so that the deck stays dry.</summary>
    public static readonly AnimalPose Submarine = Stand with
    {
        HeadUp = 0.20f,
        HeadPitch = 0.05f,
        StepLength = 0.80f,
    };
}
