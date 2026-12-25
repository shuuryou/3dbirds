using System.Numerics;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>Everything that makes one <see cref="House"/> different from the next. Lengths in meters.</summary>
public sealed record HouseStyle
{
    public float Width { get; init; } = 8;
    public float Depth { get; init; } = 6;

    /// <summary>Height of the walls, and of the roof on top of them.</summary>
    public float Wall { get; init; } = 2.8f;
    public float Roof { get; init; } = 2.6f;

    /// <summary>
    /// How far the walls go on below the floor, so that a slope leaves no gap. 0 for a house on a deck, where one would
    /// see them from below.
    /// </summary>
    public float Foundation { get; init; } = 0.5f;

    /// <summary>How far the roof sticks out over the walls.</summary>
    public float Eaves { get; init; } = 0.55f;

    /// <summary>Thickness of the snow on the roof, 0 for none.</summary>
    public float Snow { get; init; }

    public Vector3 WallColor { get; init; } = Hex(0xB9A78C);
    public Vector3 RoofColor { get; init; } = Hex(0x7A3B34);
    public Vector3 TrimColor { get; init; } = Hex(0xF1EDE4);
    public Vector3 DoorColor { get; init; } = Hex(0x5A3A2A);
    public Vector3 ChimneyColor { get; init; } = Hex(0x8A5A4A);
    public Vector3 WindowColor { get; init; } = Hex(0xFF8C34);

    /// <summary>How brightly the windows are lit from inside.</summary>
    public float WindowGlow { get; init; } = 0.62f;

    /// <summary>
    /// For a scene that follows the clock: the switches of its windows, taken in turn. Empty for windows that are
    /// always lit.
    /// </summary>
    public LightSwitch[] Lamps { get; init; } = [];

    /// <summary>Along the front.</summary>
    public int Windows { get; init; } = 3;
    public bool HasChimney { get; init; } = true;

    /// <summary>Upright boards on the walls.</summary>
    public bool Planks { get; init; }
}
