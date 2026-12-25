using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Bay;

/// <summary>
/// The left side of <see cref="PelicanCoast"/>: a walkway out to sea that ends in a wide platform, with a hut on it and
/// a boat beside it.
/// </summary>
static class Pier
{
    const float MiddleX = -13.5f;
    const float DeckHeight = 1.55f;         // meters above the water, to the middle of a plank
    const float PlankThickness = 0.12f;
    const float PlankGap = 0.42f;
    const float LandEnd = 7;                // z, where the walkway begins
    const float SeaEnd = -11;
    const float PlatformLeft = MiddleX - 5.2f;
    const float PlatformRight = MiddleX + 5.6f;
    const float BeamThickness = 0.18f;

    static readonly Vector3 Wood = Hex(0x8D7355);
    static readonly Vector3 WetWood = Hex(0x5F4C3A);

    public static void Add(Stage stage)
    {
        LayDeck(stage);
        LayBeams(stage);
        BuildSteps(stage);
        DrivePiles(stage);
        BuildHut(stage);
        RowingBoat.Add(stage, new(MiddleX + 6.5f, 0.05f, -4.5f), yaw: 25);
    }

    static void LayDeck(Stage stage)
    {
        for (float z = LandEnd; z > SeaEnd; z -= PlankGap)
        {
            stage.Solid.Box(new(MiddleX, DeckHeight, z), new(3.4f, PlankThickness, 0.36f),
                Wood.Jitter(stage.Rng, 0.14f));
        }
        for (float x = PlatformLeft; x < PlatformRight; x += PlankGap)
        {
            stage.Solid.Box(new(x, DeckHeight, -13.4f), new(0.36f, PlankThickness, 5.6f),
                Wood.Jitter(stage.Rng, 0.14f));
        }
    }

    /// <summary>What the planks lie on: long beams, and below those the short ones from pile to pile.</summary>
    static void LayBeams(Stage stage)
    {
        const float underPlanks = DeckHeight - PlankThickness / 2 - BeamThickness / 2;
        const float length = LandEnd - SeaEnd;
        const float platformWidth = PlatformRight - PlatformLeft;
        foreach (int side in new[] { -1, 1 })
        {
            stage.Solid.Box(new(MiddleX + side * 1.35f, underPlanks, (LandEnd + SeaEnd) / 2),
                new(BeamThickness, BeamThickness, length), WetWood);
            stage.Solid.Box(new((PlatformLeft + PlatformRight) / 2, underPlanks, -13.4f + side * 2.72f),
                new(platformWidth, BeamThickness, BeamThickness), WetWood);
        }
        for (float z = 5; z > -10; z -= 3)
        {
            stage.Solid.Box(new(MiddleX, underPlanks - BeamThickness, z), new(3.7f, BeamThickness, BeamThickness),
                WetWood);
        }
    }

    /// <summary>Down to the beach, for whoever comes on foot.</summary>
    static void BuildSteps(Stage stage)
    {
        const int number = 3;
        const float rise = 0.30f;               // meters from one step to the next
        const float depth = 0.36f;
        const float width = 1.9f;
        const float edge = LandEnd + 0.18f;     // of the first plank
        for (int i = 1; i <= number; i++)
        {
            stage.Solid.Box(new(MiddleX, DeckHeight - i * rise, edge + (i - 0.5f) * depth),
                new(width, 0.09f, depth), Wood * (i % 2 == 0 ? 0.94f : 1.04f));
        }

        // A sloping board on either side, from the deck down into the sand.
        var top = new Vector3(0, DeckHeight - 0.12f, edge - 0.05f);
        var bottom = top + new Vector3(0, -rise, depth) * (number + 1);
        var upward = new Vector3(0, 0.13f, 0);
        foreach (int side in new[] { -1, 1 })
        {
            float inner = MiddleX + side * width / 2;
            AddBoard(stage.Solid, top with { X = inner }, bottom with { X = inner }, upward, thickness: side * 0.08f);
        }
    }

    /// <summary>An upright board between two points, that may slope.</summary>
    /// <param name="halfHeight">From its middle to its upper edge.</param>
    /// <param name="thickness">In meters, to the right; below zero to the left.</param>
    static void AddBoard(MeshBuilder mesh, Vector3 from, Vector3 to, Vector3 halfHeight, float thickness)
    {
        var aside = new Vector3(thickness, 0, 0);
        mesh.Quad(from - halfHeight, to - halfHeight, to + halfHeight, from + halfHeight, Wood);
        mesh.Quad(from - halfHeight + aside, to - halfHeight + aside, to + halfHeight + aside,
            from + halfHeight + aside, Wood);
        mesh.Quad(from + halfHeight, to + halfHeight, to + halfHeight + aside, from + halfHeight + aside, Wood);
        mesh.Quad(to - halfHeight, to + halfHeight, to + halfHeight + aside, to - halfHeight + aside, Wood);
    }

    static void DrivePiles(Stage stage)
    {
        for (float z = 5; z > -10; z -= 3)
        {
            AddPile(stage, MiddleX - 1.85f, z, 2.45f);
            AddPile(stage, MiddleX + 1.85f, z, 2.45f);
        }
        for (float x = MiddleX - 5.3f; x < MiddleX + 5.8f; x += 2.7f)
        {
            AddPile(stage, x, -10.4f, 2.4f);
            AddPile(stage, x, -16.4f, 2.4f);
        }
    }

    /// <summary>A pile with a white cap, each a seat for one pelican.</summary>
    static void AddPile(Stage stage, float x, float z, float top)
    {
        var capBottom = new Vector3(x, top, z);
        var capTop = new Vector3(x, top + 0.06f, z);
        stage.Solid.Tube(new(x, -3, z), capBottom, 0.19f, 0.17f, 7, WetWood);
        stage.Solid.Tube(capBottom, capTop, 0.21f, 0.16f, 7, Hex(0xE8E4D8));
        stage.SideA.Add(new Perch(capTop, Vector3.UnitY));
    }

    static void BuildHut(Stage stage)
    {
        const float hutX = MiddleX - 1.2f;
        const float hutZ = -13.6f;
        const float floor = DeckHeight + 0.05f;
        House.Add(stage, new(hutX, floor, hutZ), yaw: 0, new HouseStyle
        {
            Width = 4.8f,
            Depth = 3.6f,
            Wall = 2.3f,
            Roof = 1.5f,
            Foundation = 0,
            Eaves = 0.4f,
            WallColor = Hex(0x5F9AA8),
            RoofColor = Hex(0xB7543C),
            TrimColor = Hex(0xF4F0E6),
            DoorColor = Hex(0xF4F0E6),
            WindowColor = Hex(0x5A7480),
            WindowGlow = 0.1f,
            Windows = 2,
            HasChimney = false,
            Planks = true,
        }, perches: null);

        // Pelicans need more elbow room than the usual roof perches give them.
        for (float x = -2.2f; x <= 2.3f; x += 1.45f)
            stage.SideA.Add(new Perch(new(hutX + x, floor + 3.98f, hutZ), Vector3.UnitY));
    }
}
