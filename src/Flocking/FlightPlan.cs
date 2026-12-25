namespace Birds3D.Flocking;

/// <summary>How the flock behaves in a particular place. Distances in meters, times in seconds.</summary>
public sealed record FlightPlan
{
    /// <summary>The height of the crossing is chosen between these two.</summary>
    public float MinHeight { get; init; } = 8;
    public float MaxHeight { get; init; } = 12;

    /// <summary>Where the crossing happens from front (+Z) to back (-Z), and how much that varies.</summary>
    public float Depth { get; init; } = -2;
    public float Sway { get; init; } = 4;

    /// <summary>Big swinging figures in the sky before landing.</summary>
    public int MinLoops { get; init; }
    public int MaxLoops { get; init; }
    public float LoopWidth { get; init; } = 12;

    /// <summary>
    /// For birds that make an entrance. They fly right across and out of the picture, turn this far from the middle,
    /// come back in good order, turn again, and only then come down. In meters; 0 for birds that just go. Replaces the
    /// loops.
    /// </summary>
    public float FlyPast { get; init; }

    /// <summary>
    /// How many birds come close to the camera on most crossings, while the others fly across as usual. That is how we
    /// get a good look at birds that are small everywhere else. 0 for none.
    /// </summary>
    public int CloseVisitors { get; init; }

    /// <summary>How long the flock rests between crossings.</summary>
    public float MinRest { get; init; } = 9;
    public float MaxRest { get; init; } = 17;
}
