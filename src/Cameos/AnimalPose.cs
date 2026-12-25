namespace Birds3D.Cameos;

/// <summary>
/// Keyframe for a quadruped. Angles are in radians and heights are relative to ground level. Hip to shoulder
/// spans about 0.6 units. Longitudinal offsets use the hip for hind paws and shoulder for front paws and head.
/// </summary>
public readonly record struct AnimalPose
{
    public float HipHeight { get; init; }
    public float ShoulderHeight { get; init; }

    /// <summary>From hip to shoulder, over the ground.</summary>
    public float Length { get; init; }

    /// <summary>How far the middle of the back is raised.</summary>
    public float Arch { get; init; }

    public float HeadForward { get; init; }
    public float HeadUp { get; init; }

    /// <summary>Positive looks down.</summary>
    public float HeadPitch { get; init; }

    public float HindPawForward { get; init; }
    public float HindPawLift { get; init; }
    public float FrontPawForward { get; init; }
    public float FrontPawLift { get; init; }

    /// <summary>1 stands on its toes, as cats and foxes do; 0 has the whole foot flat on the ground.</summary>
    public float HeelUp { get; init; }

    /// <summary>How far it travels in one cycle of its four legs. 0 keeps the paws where they are.</summary>
    public float StepLength { get; init; }

    /// <summary>The tail leaves the body at this angle above level, and bends by the other two at each joint.</summary>
    public float TailRise { get; init; }
    public float TailCurl { get; init; }
    public float TailTurn { get; init; }

    /// <summary>0 is upright, 1 is flat against the head.</summary>
    public float EarsBack { get; init; }

    /// <summary>1 is wide open, 0 is shut.</summary>
    public float EyesOpen { get; init; }

    /// <summary>Slides every number from <paramref name="a"/> (0) to <paramref name="b"/> (1).</summary>
    public static AnimalPose Blend(AnimalPose a, AnimalPose b, float share)
    {
        float Mix(float from, float to) => from + (to - from) * share;

        return new AnimalPose
        {
            HipHeight = Mix(a.HipHeight, b.HipHeight),
            ShoulderHeight = Mix(a.ShoulderHeight, b.ShoulderHeight),
            Length = Mix(a.Length, b.Length),
            Arch = Mix(a.Arch, b.Arch),
            HeadForward = Mix(a.HeadForward, b.HeadForward),
            HeadUp = Mix(a.HeadUp, b.HeadUp),
            HeadPitch = Mix(a.HeadPitch, b.HeadPitch),
            HindPawForward = Mix(a.HindPawForward, b.HindPawForward),
            HindPawLift = Mix(a.HindPawLift, b.HindPawLift),
            FrontPawForward = Mix(a.FrontPawForward, b.FrontPawForward),
            FrontPawLift = Mix(a.FrontPawLift, b.FrontPawLift),
            HeelUp = Mix(a.HeelUp, b.HeelUp),
            StepLength = Mix(a.StepLength, b.StepLength),
            TailRise = Mix(a.TailRise, b.TailRise),
            TailCurl = Mix(a.TailCurl, b.TailCurl),
            TailTurn = Mix(a.TailTurn, b.TailTurn),
            EarsBack = Mix(a.EarsBack, b.EarsBack),
            EyesOpen = Mix(a.EyesOpen, b.EyesOpen),
        };
    }
}
