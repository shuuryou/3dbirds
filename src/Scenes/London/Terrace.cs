using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.London;

/// <summary>
/// Six houses in a row, and behind each of them a garden that is exactly as wide as the house and completely different
/// from the one next door. The row runs away from us at a slant, so everything in it is placed with two numbers of its
/// own: how far along the row, from the near end, and how far out into the gardens. In meters.
/// </summary>
sealed class Terrace(Stage stage)
{
    const int Houses = 6;
    const float HouseWidth = 5.2f;
    const float GardenLength = 9;
    const float Slant = -42;                // degrees; 0 would be straight across the picture
    const float GardenRise = 1.1f;          // the houses stand this much higher than the lawn

    static readonly Vector2 NearEnd = new(22.6f, 2.4f);
    static readonly Vector2 AlongRow = new(-MathF.Cos(Slant * MathF.PI / 180), MathF.Sin(Slant * MathF.PI / 180));
    static readonly Vector2 Outward = new(MathF.Sin(Slant * MathF.PI / 180), MathF.Cos(Slant * MathF.PI / 180));

    static readonly Vector3 Stock = Hex(0xA98A5E);
    static readonly Vector3 RedBrick = Hex(0xA05A42);
    static readonly Vector3 Sooty = Hex(0x8C7452);
    static readonly Vector3 PaleMortar = Hex(0x9A8E78);

    /// <summary>From places along the row to places in the scene, as (x, z).</summary>
    static Vector2 Place(float along, float outward) => NearEnd + AlongRow * along + Outward * outward;

    Vector3 Spot(float along, float outward)
    {
        var place = Place(along, outward);
        return stage.OnGround(place.X, place.Y);
    }

    static (float Along, float Outward) Locate(float x, float z)
    {
        var fromEnd = new Vector2(x, z) - NearEnd;
        return (Vector2.Dot(fromEnd, AlongRow), Vector2.Dot(fromEnd, Outward));
    }

    /// <summary>How surely a place belongs to the houses and their gardens, 0..1.</summary>
    static float InRow(float along) => SmoothStep(Houses * HouseWidth + 3, Houses * HouseWidth, along);

    /// <summary>The gardens climb gently toward the houses.</summary>
    public static float HeightAt(float x, float z)
    {
        var (along, outward) = Locate(x, z);
        return GardenRise * SmoothStep(GardenLength - 0.5f, 1.5f, outward) * InRow(along);
    }

    /// <summary>Paving at the kitchen door, grass, and a bed along one side. Null outside the gardens.</summary>
    public static Vector3? ColorAt(float x, float z)
    {
        var (along, outward) = Locate(x, z);
        if (outward is < -9 or > GardenLength || along > Houses * HouseWidth) return null;
        int garden = (int)MathF.Floor(along / HouseWidth);
        float across = along / HouseWidth - garden;
        if (outward < 3.4f) return Hex(0xB4A78F) * (0.9f + 0.2f * Noise(x * 2, z * 2));
        if (across > 0.80f) return Hex(0x6B5140);
        var grass = Mix(Hex(0x6E9A40), Hex(0x87AA4C), Noise(garden * 7.3f, 1));
        return grass * (0.9f + 0.2f * Noise(x * 0.9f, z * 0.9f));
    }

    /// <summary>
    /// 1 on the lawn in front of the gardens, 0 outside it, and something in between along the edges.
    /// </summary>
    public static float OnLawn(float x, float z)
    {
        var (along, outward) = Locate(x, z);
        float beforeGardens = along > Houses * HouseWidth + 1 ? 1
            : SmoothStep(GardenLength + 0.3f, GardenLength + 1.6f, outward);
        return beforeGardens * SmoothStep(-13.5f, -11.5f, z) * SmoothStep(16.6f, 15.4f, z);
    }

    /// <summary>On the brick wall in front of the fourth garden, on the side of the lawn.</summary>
    public static WallTap TapOnWall(Stage stage)
    {
        const float height = 0.52f;
        const float fromWall = 0.33f;       // from the middle of the wall, in meters
        var place = Place(3.45f * HouseWidth, GardenLength + fromWall);
        var mouth = stage.OnGround(place.X, place.Y) + new Vector3(0, height, 0);
        return new WallTap(mouth, new Vector3(Outward.X, 0, Outward.Y), height);
    }

    public void Build(List<Perch> perches)
    {
        BuildHouses(perches);
        BuildWalls();
        FillGardens();
        StringTelephoneWires(perches);
    }

    // ---- Houses -------------------------------------------------------------------------------------------

    void BuildHouses(List<Perch> perches)
    {
        TerracedHouseStyle[] styles =
        [
            new() { Brick = Stock, Door = Hex(0x2F5D72), Pots = 6, IsLast = true },
            new() { Brick = RedBrick, Door = Hex(0xE4E0D2), Pots = 5, KitchenHeight = 4.5f, IsKitchenLeft = false },
            new() { Brick = Stock, Door = Hex(0x4E7A5A), Pots = 7, HasSkylight = true },
            new() { Brick = Sooty, Door = Hex(0xB5523C), Pots = 5, IsKitchenLeft = false, SmokingPot = 1 },
            new() { Brick = RedBrick * 1.06f, Door = Hex(0xD8B24A), Pots = 6, KitchenHeight = 4.5f },
            new() { Brick = Stock * 0.95f, Door = Hex(0x5B6FA0), Pots = 6, IsKitchenLeft = false },
        ];
        for (int i = 0; i < Houses; i++)
        {
            var style = styles[i] with { Width = HouseWidth, Mortar = PaleMortar };
            // The far chimneys belong to the scenery. A bird up there would be a green dot.
            bool isNearby = i < 4;
            TerracedHouse.Add(stage, Spot((i + 0.5f) * HouseWidth, 0), Slant, style, isNearby ? perches : null);
        }
        foreach (int i in new[] { 1, 2, 4 })
        {
            // Beside the chimney, and all of them pointing at Crystal Palace.
            var roof = Spot((i + 0.62f) * HouseWidth, -3.6f) with { Y = GardenRise + TerracedHouse.Ridge - 0.3f };
            Aerial.Add(stage, roof, boomHeight: stage.Between(1.7f, 2.2f), yaw: 24, length: 1.7f,
                i < 4 ? perches : null);
        }
        GrowWisteria(house: 2);
        GrowWisteria(house: 0);
    }

    /// <summary>
    /// Up beside the garden door, over it, and then between the two bedroom windows to the eaves. It has to turn there,
    /// because these houses have their kitchen on the left.
    /// </summary>
    void GrowWisteria(int house)
    {
        stage.Solid.At(Spot((house + 0.5f) * HouseWidth, 0), Slant, scale: 1, () =>
            Wisteria.Add(stage, new(2.20f, 0, 0.24f),
                [new(0.04f, 1.4f, -0.07f), new(-0.10f, 2.5f, -0.08f), new(-0.85f, 2.92f, -0.08f),
                    new(-1.60f, 2.98f, -0.08f), new(-1.93f, 3.7f, -0.08f), new(-1.98f, 4.6f, -0.08f),
                    new(-1.80f, 5.3f, -0.08f)], clusters: 46));
    }

    // ---- Gardens ------------------------------------------------------------------------------------------

    void BuildWalls()
    {
        for (int i = 0; i <= Houses; i++)
        {
            float along = i * HouseWidth;
            LowBrickWall.Add(stage, Place(along, GardenLength), Place(along, 0), height: 1.25f, Sooty, PaleMortar);
        }
        for (int i = 0; i < Houses; i++)
        {
            var left = Place((i + 1) * HouseWidth, GardenLength);
            var right = Place(i * HouseWidth, GardenLength);
            if (i % 3 == 1) AddPickets(left, right);
            else if (i % 3 == 0) LowBrickWall.Add(stage, left, right, height: 0.95f, RedBrick, PaleMortar);
            else AddHedge(left, right);
        }
        // The rest of our own garden, as far as the tree and beyond.
        LowBrickWall.Add(stage, new(-34, -15), Place(Houses * HouseWidth, GardenLength), 1.35f, Stock * 0.95f,
            PaleMortar);
    }

    void AddPickets(Vector2 from, Vector2 to)
    {
        const int pickets = 23;
        const float toWall = 0.25f;         // meters; closer than that, the last one would be in the brickwork
        var mesh = stage.Solid;
        var white = Hex(0xEFEDE4);
        var along = Vector2.Normalize(to - from);
        var half = new Vector3(along.X, 0, along.Y) * 0.065f;
        var first = from + along * toWall;
        var last = to - along * toWall;
        for (int i = 0; i < pickets; i++)
        {
            var place = Vector2.Lerp(first, last, i / (pickets - 1f));
            var foot = stage.OnGround(place.X, place.Y);
            var up = new Vector3(0, 0.95f, 0);
            mesh.Quad(foot - half, foot + half, foot + half + up, foot - half + up, white);
            mesh.Tri(foot - half + up, foot + half + up, foot + up * 1.13f, white);
        }
        foreach (float height in new[] { 0.28f, 0.72f })
        {
            var rail = new Vector3(0, height, -0.05f);
            mesh.Tube(stage.OnGround(from.X, from.Y) + rail, stage.OnGround(to.X, to.Y) + rail, 0.035f, 0.035f, 4,
                white);
        }
    }

    void AddHedge(Vector2 from, Vector2 to)
    {
        const int heaps = 9;
        for (int i = 0; i < heaps; i++)
        {
            var place = Vector2.Lerp(from, to, (i + 0.5f) / heaps);
            stage.Solid.Blob(stage.OnGround(place.X, place.Y) + new Vector3(0, 0.55f, 0), new(0.52f, 0.62f, 0.42f),
                detail: 2, lumpiness: 0.13f, stage.Rng.Next(),
                direction => (Hex(0x4E7A35) * (0.82f + 0.25f * direction.Y)).Jitter(stage.Rng, 0.12f));
        }
    }

    void FillGardens()
    {
        var mesh = stage.Solid;
        PlantBeds();

        // From the near end: the one with the shed, the one with the tomatoes, the one with the washing.
        mesh.At(Spot(3.3f, 5.6f), Slant + 6, scale: 1, () =>
            GardenShed.Add(mesh, new(2.4f, 2.7f, 2.4f), Hex(0x7FA096), stage.Rng));
        mesh.At(Spot(HouseWidth + 2.0f, 5.9f), Slant, scale: 1, () =>
            Greenhouse.Add(mesh, new(2.3f, 2.5f, 3.2f), stage.Rng));
        HangWashing(garden: 2);

        // The one with ambitions.
        Topiary.Add(stage, Spot(3.42f * HouseWidth, 6.6f), yaw: -72);

        // The one with children, and the one with nothing but roses.
        AddPaddlingPool(Spot(4.45f * HouseWidth, 6.2f));
        LeafTree.Add(stage, Spot(5.35f * HouseWidth, 5.2f), height: 4.6f, [Hex(0x7BA048), Hex(0x6A923F)], perches: null,
            spread: 0.34f, heaps: 8);
    }

    /// <summary>A dark bed along one side of every garden, and whatever its owner thinks belongs there.</summary>
    void PlantBeds()
    {
        Vector3[] roses = [Hex(0xE58CA4), Hex(0xF0E3C2), Hex(0xD0364A), Hex(0xF2B26E), Hex(0xF4EFE6), Hex(0xE06A8A)];
        for (int i = 0; i < Houses; i++)
        {
            for (int bush = 0; bush < 4; bush++)
            {
                var spot = Spot((i + 0.89f) * HouseWidth, 3.9f + bush * 1.35f);
                if (i == 2 && bush == 3) continue;          // it would hide the pigeon
                if ((bush + i) % 3 == 2)
                {
                    for (int spire = 0; spire < 4; spire++)
                        FlowerSpire.Add(stage,
                            spot + new Vector3(stage.Between(-0.4f, 0.4f), 0, stage.Between(-0.4f, 0.4f)),
                            stage.Between(1.2f, 1.9f), bells: 26, spire % 2 == 0 ? Hex(0x7C6FCB) : Hex(0xD06AA4));
                    continue;
                }
                RoseBush.Add(stage, spot, new(0.62f, stage.Between(0.5f, 0.8f)), leaves: 110, roses: 9, roses[i]);
            }
        }
    }

    void HangWashing(int garden)
    {
        var from = Spot((garden + 0.92f) * HouseWidth, 7.2f);
        var to = Spot((garden + 0.10f) * HouseWidth, 4.4f);
        foreach (var foot in new[] { from, to })
            stage.Solid.Tube(foot, foot + new Vector3(0, 2.45f, 0), 0.06f, 0.05f, 6, Hex(0x8A9094));
        WashingLine.AddBetween(stage, from + new Vector3(0, 2.4f, 0), to + new Vector3(0, 2.4f, 0));
    }

    void AddPaddlingPool(Vector3 at)
    {
        var mesh = stage.Solid;
        const int pieces = 18;
        for (int i = 0; i < pieces; i++)
        {
            float angle = i * MathF.Tau / pieces;
            float next = (i + 1) * MathF.Tau / pieces;
            foreach (int ring in new[] { 0, 1 })
                mesh.Tube(at + OnCircle(angle, 1.15f, 0.14f + ring * 0.24f),
                    at + OnCircle(next, 1.15f, 0.14f + ring * 0.24f),
                    0.13f, 0.13f, 7, ring == 0 ? Hex(0xE2574C) : Hex(0xF3D04E), caps: false);
        }
        mesh.Tube(at + new Vector3(0, 0.30f, 0), at + new Vector3(0, 0.31f, 0), 1.08f, 1.08f, 18, Hex(0x74B7D0));
    }

    // ---- Wires --------------------------------------------------------------------------------------------

    /// <summary>To every house, between the two bedroom windows and just below the eaves.</summary>
    void StringTelephoneWires(List<Perch> perches)
    {
        const float underEaves = 0.62f;     // meters
        var pole = new TelephonePole(stage, Spot(8.6f, GardenLength + 1.2f));
        for (int house = 0; house < Houses; house++)
        {
            // The second house has a tall kitchen, and we would not see the bracket behind its roof.
            float aside = house == 1 ? 0.35f : 0;
            var foot = Spot((house + 0.5f) * HouseWidth + aside, 0);
            pole.ConnectHouse(foot + new Vector3(0, TerracedHouse.Eaves - underEaves, 0), Slant,
                house < 4 ? perches : null);
        }
    }
}
