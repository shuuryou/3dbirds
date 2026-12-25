namespace Birds3D.Cameos.Shapeshifter;

/// <summary>The repertoire of a tanuki, in its own shape and in two others. See <see cref="AnimalPose"/>.</summary>
static class TanukiPose
{
    // ---- As a lantern: the hips carry the stone, and the head stays in the middle of the light box -----------

    /// <summary>With the paws folded underneath and the eyes shut, one could hardly tell.</summary>
    public static readonly AnimalPose StoneCold = Lantern(LanternDisguise.LowestHip);

    public static readonly AnimalPose Peeping = StoneCold with { EyesOpen = 1 };

    /// <summary>On tiptoe, in small quick steps, with the tail up.</summary>
    public static readonly AnimalPose Sneaking = Lantern(0.41f) with
    {
        EyesOpen = 1,
        StepLength = 0.30f,
        TailRise = 0.30f,
        TailCurl = 0.10f,
    };

    /// <summary>Caught in the middle of a step.</summary>
    public static readonly AnimalPose Caught = Sneaking with
    {
        EyesOpen = 1.25f, StepLength = 0, TailRise = 0.75f, TailCurl = 0,
    };

    static AnimalPose Lantern(float hipHeight) => new()
    {
        HipHeight = hipHeight,
        ShoulderHeight = hipHeight,
        Length = 0.26f,
        HeadForward = -0.13f,
        HeadUp = 0.345f,
        HeelUp = 1,
        TailRise = -0.1f,
        TailCurl = 0.03f,
    };

    // ---- As itself -------------------------------------------------------------------------------------------

    public static readonly AnimalPose Sit = new()
    {
        HipHeight = 0.20f,
        ShoulderHeight = 0.44f,
        Length = 0.26f,
        Arch = 0.02f,
        HeadForward = 0.10f,
        HeadUp = 0.27f,
        HindPawForward = 0.20f,
        FrontPawForward = 0.05f,
        TailRise = -0.35f,
        TailCurl = 0.10f,
        TailTurn = 0.16f,
        EyesOpen = 1,
    };

    public static readonly AnimalPose Startled = Sit with { HeadUp = 0.31f, EyesOpen = 1.35f, TailRise = 0.5f };

    // ---- As a kettle -----------------------------------------------------------------------------------------

    public static readonly AnimalPose KettleStand = new()
    {
        HipHeight = 0.30f,
        ShoulderHeight = 0.30f,
        Length = 0.34f,
        HeadForward = 0.36f,
        HeadUp = 0.24f,
        HeelUp = 1,
        TailRise = 0.55f,
        TailCurl = 0.08f,
        EyesOpen = 1,
    };

    public static readonly AnimalPose KettleStroll = KettleStand with
    {
        StepLength = 0.36f, TailRise = 0.85f, EyesOpen = 0.8f,
    };
}
