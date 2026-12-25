using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// Who was here? The numbers are repeated in prints.frag, where each has its formula; the last one there
/// takes whatever is left over. Keep the two in step.
/// </summary>
public enum PrintShape
{
    /// <summary>Three toes forward and one back: nearly every bird that sits on branches.</summary>
    Songbird = 0,

    /// <summary>Three toes, spread wide. The fourth is so high up the leg that it never touches the ground.</summary>
    Crane = 1,

    /// <summary>Two toes forward and two back, for climbing and for grabbing: parrots, owls.</summary>
    Parrot = 2,

    /// <summary>Three toes with skin between them.</summary>
    Webbed = 3,

    /// <summary>All four toes with skin between them. Only pelicans and their relatives have that.</summary>
    Pelican = 4,

    /// <summary>A cat walks with its claws in.</summary>
    Cat = 5,

    /// <summary>A fox, a dog or a tanuki cannot do that, so in front of each toe there is a dot.</summary>
    Dog = 6,

    /// <summary>Two halves, pointed in front: sheep, warthogs, moose.</summary>
    Hoof = 7,

    /// <summary>A round pillar with a row of nails.</summary>
    Tortoise = 8,
    Slipper = 9,

    /// <summary>A sole and a heel, with nothing in between.</summary>
    Boot = 10,

    /// <summary>The foot of a stone lantern. It should not be possible to find more than one of these.</summary>
    Lantern = 11,

    // From here on not a stamp but a line: these are pressed by something that rolls or slides.
    Tire = 12,
    Runner = 13,
}

/// <summary>One mark in soft ground. Lengths in meters, times in seconds.</summary>
/// <param name="Place">On the ground: the middle of a foot, or the point where a line begins.</param>
/// <param name="Yaw">Which way it points, in radians: 0 is toward the viewer.</param>
/// <param name="Size">The length of a foot, or the width of a line.</param>
/// <param name="Length">Of a line. For a foot it means nothing.</param>
/// <param name="Strength">How clear it is, 0..1.</param>
/// <param name="Born">When it was made, on the clock of <see cref="Footprints"/>.</param>
/// <param name="Number">How many there were before it, or <see cref="Old"/>.</param>
public readonly record struct Print(PrintShape Shape, Vector3 Place, float Yaw, float Size, float Length,
    float Strength, float Born, int Number)
{
    /// <summary>The number of all prints that were there before we came. They never fade.</summary>
    public const int Old = -1;

    public bool IsLine => Shape >= PrintShape.Tire;

    public Vector3 Forward => new(MathF.Sin(Yaw), 0, MathF.Cos(Yaw));
}
