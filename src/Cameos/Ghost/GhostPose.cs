namespace Birds3D.Cameos.Ghost;

/// <summary>
/// How the sheet hangs at a moment. As with the animals, the script only names poses, and the sheet slides from one
/// into the next. Shares run from 0 to 1.
/// </summary>
public sealed record GhostPose
{
    /// <summary>From the ground to the crown, in meters.</summary>
    public float Height { get; init; } = 1.95f;

    /// <summary>1 is normal; more is a deep breath.</summary>
    public float Width { get; init; } = 1;

    /// <summary>How far the arms push the cloth out, and how high they are held.</summary>
    public float Arms { get; init; } = 0.25f;
    public float ArmsUp { get; init; }

    /// <summary>Head and shoulders lean forward: for a sigh or a polite bow. Below zero they lean back.</summary>
    public float Bow { get; init; }

    /// <summary>How far the mouth is open. More than 1 would be a scream, and it is not that kind of ghost.</summary>
    public float Mouth { get; init; } = 0.12f;

    /// <summary>1 has the corners of the mouth up, -1 has them down.</summary>
    public float Smile { get; init; } = 1;
    public float Eyes { get; init; } = 1;

    /// <summary>1 is a sheet pressed flat against something in front of it.</summary>
    public float Flat { get; init; }

    /// <summary>1 is a sheet on the ground with nobody in it.</summary>
    public float Heap { get; init; }

    public static readonly GhostPose Float = new();
    public static readonly GhostPose Inhale = new()
        { Height = 2.15f, Width = 1.12f, Arms = 0.55f, ArmsUp = 0.3f, Bow = -0.25f, Mouth = 0.25f, Smile = 0 };
    public static readonly GhostPose Boo = new()
        { Height = 2.35f, Width = 1.1f, Arms = 1.1f, ArmsUp = 1, Bow = 0.35f, Mouth = 0.85f,
            Smile = 0.4f, Eyes = 1.1f };
    public static readonly GhostPose BigBoo = Boo with
        { Height = 2.9f, Width = 1.32f, Arms = 1.3f, Mouth = 1, Eyes = 1.15f };
    public static readonly GhostPose Deflated = new()
        { Height = 1.55f, Width = 0.98f, Arms = 0.08f, Bow = 0.75f, Mouth = 0.08f, Smile = -0.8f,
            Eyes = 0.85f };
    public static readonly GhostPose Seated = new()
        { Height = 1.25f, Width = 1.08f, Arms = 0.12f, Bow = 0.80f, Mouth = 0.08f, Smile = -0.7f,
            Eyes = 0.85f };
    public static readonly GhostPose Attentive = new()
        { Height = 1.45f, Arms = 0.15f, Mouth = 0.15f, Smile = 0.3f, Eyes = 1.1f };
    public static readonly GhostPose Fright = new()
        { Height = 3.1f, Width = 0.72f, Arms = 0.9f, ArmsUp = 1.7f, Bow = -0.2f, Mouth = 1, Smile = -0.3f,
            Eyes = 1.35f };
    public static readonly GhostPose Flee = new()
        { Height = 1.75f, Width = 0.95f, Arms = 0.9f, ArmsUp = 0.7f, Bow = 0.9f, Mouth = 0.8f, Smile = -0.3f,
            Eyes = 1.25f };
    public static readonly GhostPose Splat = new()
        { Height = 2.1f, Width = 1.25f, Arms = 1.1f, ArmsUp = 0.9f, Flat = 1 };
    public static readonly GhostPose Sliding = Splat with { Height = 1.0f, Width = 1.35f, Arms = 0.7f, ArmsUp = 0.2f };
    public static readonly GhostPose Crumpled = new() { Height = 0.5f, Heap = 1, Arms = 0 };
    public static readonly GhostPose Peek = new() { Height = 1.35f, Arms = 0.1f, Mouth = 0.15f, Eyes = 1.1f };
    public static readonly GhostPose Proud = new()
        { Height = 2.3f, Width = 1.06f, Arms = 0.7f, ArmsUp = 1.2f, Bow = -0.3f, Mouth = 0.6f, Eyes = 1.05f };
    public static readonly GhostPose Curtsy = new()
        { Height = 1.8f, Arms = 0.8f, ArmsUp = 0.05f, Bow = 1.0f, Mouth = 0.2f, Eyes = 0.9f };
    public static readonly GhostPose Wave = new()
        { Height = 2.05f, Arms = 0.8f, ArmsUp = 1.3f, Mouth = 0.4f, Eyes = 1.05f };

    public static GhostPose Blend(GhostPose a, GhostPose b, float share)
    {
        float Mix(Func<GhostPose, float> value) => float.Lerp(value(a), value(b), share);
        return new GhostPose
        {
            Height = Mix(pose => pose.Height),
            Width = Mix(pose => pose.Width),
            Arms = Mix(pose => pose.Arms),
            ArmsUp = Mix(pose => pose.ArmsUp),
            Bow = Mix(pose => pose.Bow),
            Mouth = Mix(pose => pose.Mouth),
            Smile = Mix(pose => pose.Smile),
            Eyes = Mix(pose => pose.Eyes),
            Flat = Mix(pose => pose.Flat),
            Heap = Mix(pose => pose.Heap),
        };
    }
}
