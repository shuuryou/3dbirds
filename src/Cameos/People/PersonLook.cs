using System.Numerics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.People;

/// <summary>
/// What somebody looks like, as opposed to what they are doing (that is a <see cref="Person"/>). To get a second
/// person, start from the first and change what differs: <c>PersonLook.Grandmother with { Coat = ... }</c>.
/// </summary>
public sealed record PersonLook
{
    /// <summary>In meters, with shoes and without a hat.</summary>
    public float Height { get; init; } = 1.55f;

    /// <summary>How wide the coat is: 1 is comfortably round, 0.8 is slim.</summary>
    public float Roundness { get; init; } = 1;

    public required Vector3 Skin { get; init; }
    public required Vector3 Cheeks { get; init; }
    public required Vector3 Hair { get; init; }
    public bool HasBun { get; init; }
    public bool HasPearls { get; init; }

    public required Vector3 Coat { get; init; }
    public required Vector3 Buttons { get; init; }
    public required Vector3 Scarf { get; init; }
    public required Vector3 ScarfStripe { get; init; }
    public required Vector3 Mittens { get; init; }
    public required Vector3 Stockings { get; init; }
    public required Vector3 Shoes { get; init; }

    /// <summary>Null goes bareheaded.</summary>
    public Vector3? Hat { get; init; }
    public Vector3 HatBand { get; init; }

    /// <summary>
    /// The grandmother everybody would like to have. Her colors are warm and clear, because at this distance a coat is
    /// most of what one sees of a person; the white hair around the face says the rest.
    /// </summary>
    public static readonly PersonLook Grandmother = new()
    {
        Skin = Hex(0xF7C49E),
        Cheeks = Hex(0xEC8B7E),
        Hair = Hex(0xF4F1EC),
        HasBun = true,
        HasPearls = true,
        Coat = Hex(0xDC4C5C),
        Buttons = Hex(0xF6E7C8),
        Scarf = Hex(0xF2B632),
        ScarfStripe = Hex(0xFBF1DA),
        Mittens = Hex(0xF2B632),
        Stockings = Hex(0x8A6A5C),
        Shoes = Hex(0x5A3527),
        Hat = Hex(0xC23A4E),
        HatBand = Hex(0xF2B632),
    };
}
