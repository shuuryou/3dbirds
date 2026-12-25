using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Market;

/// <summary>
/// A stout tower with a clock, a gallery for the trumpeters and a pointed hat, behind the houses. The clock is right.
/// It is the one thing on this square that knows what time it is on your side of the glass.
/// </summary>
static class ChurchTower
{
    const float HalfWidth = 2.7f;           // meters
    const float WallTop = 17.5f;
    const float ClockHeight = 14.6f;
    const float Quarter = MathF.Tau / 4;

    static readonly Vector3 Stone = Hex(0x9A8478);
    static readonly Vector3 PaleStone = Hex(0xBCA692);
    static readonly Vector3 Snow = Hex(0xB9C6E6);
    static readonly Vector3 DialLight = Hex(0xFFE6B0);
    static readonly Vector3 HourMark = Hex(0x1E1A20);

    public static void Add(Stage stage, Vector3 at)
    {
        var mesh = stage.Solid;
        mesh.At(at, yawDegrees: 0, scale: 1, () => Build(mesh, stage.DayCycle?.Households.Watchman));
        var dial = at + new Vector3(0, ClockHeight, HalfWidth + 0.14f);
        ClockHands.Add(stage, dial, radius: 1.38f, width: 0.13f);
    }

    /// <param name="watchman">His lamp, up there under the roof. The floodlights are on the switch of the town.</param>
    static void Build(MeshBuilder mesh, LightSwitch? watchman)
    {
        // Floodlit from the square, so it is brighter at the bottom than at the top.
        const int floors = 5;
        for (int floor = 0; floor < floors; floor++)
        {
            float bottom = WallTop * floor / floors;
            mesh.Glow = 0.30f - 0.03f * floor;
            const float height = WallTop / floors;
            mesh.Box(new(0, bottom + height / 2, 0), new(HalfWidth * 2, height, HalfWidth * 2), Stone);
            foreach (int side in new[] { -1, 1 })
            {
                for (int stone = 0; stone < 4; stone++)     // corner stones, long and short in turn
                {
                    float width = stone % 2 == 0 ? 0.9f : 0.55f;
                    mesh.Box(new(side * (HalfWidth + 0.03f - width / 2), bottom + (stone + 0.5f) * WallTop / floors / 4,
                        HalfWidth), new(width, WallTop / floors / 4 - 0.08f, 0.12f), PaleStone);
                }
            }
        }
        AddOpenings(mesh);
        AddDial(mesh);
        AddGallery(mesh);
        AddHat(mesh, watchman);
        AddNave(mesh);
    }

    static void AddOpenings(MeshBuilder mesh)
    {
        mesh.Glow = 1.0f;
        mesh.IsPane = mesh.Switch != null;
        foreach (int side in new[] { -1, 1 })
        {
            var sill = new Vector3(side * 1.0f, 9.0f, HalfWidth + 0.06f);
            var half = new Vector3(0.42f, 0, 0);
            var up = new Vector3(0, 2.1f, 0);
            mesh.Quad(sill - half, sill + half, sill + half + up, sill - half + up, Hex(0xE09A4A));
            mesh.Tri(sill - half + up, sill + half + up, sill + up * 1.38f, Hex(0xE09A4A));
        }
        mesh.IsPane = false;
        mesh.Glow = 0;
    }

    static void AddDial(MeshBuilder mesh)
    {
        var middle = new Vector3(0, ClockHeight, HalfWidth);
        mesh.Glow = 0.5f;
        mesh.Tube(middle, middle + new Vector3(0, 0, 0.08f), 1.55f, 1.55f, 28, Hex(0xC89A48));
        mesh.Glow = 1.05f;
        mesh.Tube(middle, middle + new Vector3(0, 0, 0.11f), 1.38f, 1.38f, 28, DialLight);
        mesh.Glow = 0;
        for (int hour = 0; hour < 12; hour++)
        {
            var (sin, cos) = MathF.SinCos(hour * MathF.Tau / 12);
            float size = hour % 3 == 0 ? 0.17f : 0.10f;
            mesh.Box(middle + new Vector3(sin * 1.16f, cos * 1.16f, 0.13f), new(size, size, 0.03f), HourMark);
        }
    }

    static void AddGallery(MeshBuilder mesh)
    {
        mesh.Glow = 0.16f;
        mesh.Box(new(0, WallTop + 0.15f, 0), new(HalfWidth * 2 + 1.0f, 0.3f, HalfWidth * 2 + 1.0f), PaleStone);
        for (int i = -4; i <= 4; i++)
            mesh.Box(new(i * 0.75f, WallTop + 0.75f, HalfWidth + 0.4f), new(0.16f, 0.9f, 0.16f), PaleStone);
        mesh.Box(new(0, WallTop + 1.25f, HalfWidth + 0.4f), new(HalfWidth * 2 + 1.0f, 0.18f, 0.25f), PaleStone);
        mesh.Glow = 0;
        mesh.Box(new(0, WallTop + 1.38f, HalfWidth + 0.4f), new(HalfWidth * 2 + 1.0f, 0.10f, 0.30f), Snow);
    }

    /// <summary>First an octagon with a window of its own, where the watchman lives; then slate, white on the side of
    /// the weather.</summary>
    static void AddHat(MeshBuilder mesh, LightSwitch? watchman)
    {
        mesh.At(Matrix4x4.CreateRotationY(Quarter / 4), () =>
        {
            mesh.Glow = 0.14f;
            mesh.Tube(new(0, WallTop, 0), new(0, WallTop + 3.2f, 0), 2.2f, 2.1f, 8, Stone);
            mesh.Glow = 0;
            mesh.Tube(new(0, WallTop + 3.2f, 0), new(0, WallTop + 4.6f, 0), 2.6f, 1.5f, 8, Snow);
            var snowySlate = Mix(Snow, Hex(0x3E4660), 0.35f);
            mesh.Tube(new(0, WallTop + 4.6f, 0), new(0, WallTop + 10.5f, 0), 1.5f, 0.05f, 8, snowySlate);
        });
        var floodlights = mesh.Switch;
        mesh.Switch = watchman;
        mesh.IsPane = watchman != null;
        mesh.Glow = 1.2f;
        mesh.Box(new(0, WallTop + 1.9f, 2.05f), new(0.55f, 0.9f, 0.1f), Hex(0xFFBC5C));
        mesh.Switch = floodlights;
        mesh.IsPane = false;
        mesh.Glow = 0.5f;
        mesh.Ball(new(0, WallTop + 10.6f, 0), new(0.22f), detail: 1, Hex(0xE0B050));
        mesh.Glow = 0;
    }

    static void AddNave(MeshBuilder mesh)
    {
        mesh.Glow = 0.14f;
        mesh.Box(new(10, 5, -1), new(15, 10, 9), Stone);
        mesh.Glow = 0;
        mesh.Quad(new(2.6f, 10, 3.8f), new(17.8f, 10, 3.8f), new(17.8f, 16.4f, -1), new(2.6f, 16.4f, -1), Snow);
    }
}
