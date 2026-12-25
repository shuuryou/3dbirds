using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// Northern lights. The curtains are made in <c>common.glsl</c>, for every pixel of the sky; this says how bright they
/// are and in which colors. They also light the land a little, as they do in reality.
/// </summary>
public sealed record Aurora
{
    /// <summary>0.4 is a quiet night, 1 is one to remember.</summary>
    public float Brightness { get; init; } = 0.6f;

    /// <summary>The bright lower edge. Oxygen, about a hundred kilometers up, shines green.</summary>
    public Vector3 Low { get; init; } = Paint.Hex(0x35F08A);

    /// <summary>What the curtains fade into at the top, where the air is thinner.</summary>
    public Vector3 High { get; init; } = Paint.Hex(0x8A4CE0);

    /// <summary>
    /// A stretch of the sky that burns brighter: how much is added, and from where to where. Places are measured to
    /// the side, per meter straight ahead: -0.5 is half a meter to the left for every meter away from the viewer.
    /// </summary>
    public float Flare { get; init; }
    public float FlareFrom { get; init; }
    public float FlareTo { get; init; }
}
