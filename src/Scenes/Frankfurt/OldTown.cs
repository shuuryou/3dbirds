using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Frankfurt;

/// <summary>
/// The far bank: a quay with lamps and trees, a row of gables, and two red sandstone churches in the floodlights. In
/// reality the square is a few streets from the river; here the streets have been left out.
/// </summary>
static class OldTown
{
    const float QuayZ = -82;
    const float Street = 0.8f;              // meters above the promenade on our side
    const float LampGap = 7.5f;

    static readonly Vector3 Sandstone = Hex(0xB0634A);
    static readonly Vector3 SandstoneDark = Hex(0x7A4338);
    static readonly Vector3 Copper = Hex(0x6FA890);
    static readonly Vector3 Slate = Hex(0x343945);
    static readonly Vector3 WarmLight = Hex(0xFFC070);

    public static void Add(Stage stage)
    {
        LayGround(stage);
        BuildQuayWall(stage);
        PlantTrees(stage);
        BuildCustomsTower(stage, new(-27, Street, -88));
        BuildGables(stage);
        BuildChapel(stage, new(29, Street, -99));
        BuildCathedral(stage, new(47, Street, -112));
    }

    static void LayGround(Stage stage)
    {
        var asphalt = Hex(0x2A2E38);
        stage.Solid.Quad(new(-420, Street, QuayZ), new(420, Street, QuayZ), new(420, Street, -420),
            new(-420, Street, -420), asphalt);
        // A last line of hills, so that the city does not end at the edge of a table.
        Ridge.Add(stage, z: -400, height: 17, vary: 6, scale: 0.05f, Hex(0x2C3A58));
    }

    /// <summary>
    /// The lamps light the wall. They are too many to be real <see cref="Lamp"/>s, so the pools of light are painted
    /// on: corners below a lamp get a bright color that shines by itself, corners in between a dark one.
    /// </summary>
    static void BuildQuayWall(Stage stage)
    {
        var mesh = stage.Solid;
        const float bottom = -3;
        var dark = Hex(0x3A2F33);
        var lit = Hex(0xC98A58);
        for (float x = -120; x < 120; x += LampGap)
        {
            float middle = x + LampGap / 2;
            float right = x + LampGap;
            mesh.Glow = 0.45f;
            foreach (var (from, to) in new[] { (x, middle), (right, middle) })
            {
                Vector3 topFrom = new(from, Street, QuayZ);
                Vector3 topTo = new(to, Street, QuayZ);
                Vector3 bottomTo = new(to, bottom, QuayZ);
                mesh.Tri(topFrom, topTo, bottomTo, dark, lit, dark);
                mesh.Tri(topFrom, new(from, bottom, QuayZ), bottomTo, dark, dark, dark);
            }
            mesh.Glow = 0;
            var lampPost = new Vector3(middle, Street, QuayZ - 0.6f);
            mesh.Tube(lampPost, lampPost + new Vector3(0, 3.2f, 0), 0.09f, 0.06f, 4, dark);
            mesh.Glow = 3.2f;
            mesh.Ball(lampPost + new Vector3(0, 3.4f, 0), new Vector3(0.30f), detail: 1, WarmLight);
            mesh.Glow = 0;
        }
        mesh.Box(new(0, Street + 0.1f, QuayZ), new(240, 0.25f, 0.5f), Hex(0x6B5550));
    }

    static void PlantTrees(Stage stage)
    {
        for (float x = -112; x < 112; x += 5.6f)
        {
            bool isInFrontOfGables = x is > -14 and < 24;
            if (isInFrontOfGables && stage.Rng.NextSingle() < 0.7f) continue;       // do not hide the best part
            var at = new Vector3(x + stage.Between(-1, 1), Street, stage.Between(-90, -87));
            var leaves = Mix(Hex(0x2C3A30), Hex(0x4A4630), stage.Rng.NextSingle());
            var bark = Hex(0x2C2624);
            var fork = at + new Vector3(0, 2.4f, 0);
            stage.Solid.Tube(at, fork, 0.2f, 0.15f, 5, bark);
            for (int heap = 0; heap < 4; heap++)
            {
                float size = stage.Between(0.9f, 1.4f);
                float level = stage.Between(3.2f, 5.0f);
                var center = at + new Vector3((heap - 1.5f) * 0.8f, level, stage.Between(-0.5f, 0.5f));
                // Each heap of leaves sits on a branch of its own, however high it is. Otherwise it would float.
                stage.Solid.Tube(fork, center, 0.13f, 0.06f, 4, bark);
                // Lit from below by the lamps on the quay.
                stage.Solid.Glow = 0.30f;
                stage.Solid.Blob(center, new(size, size * 0.85f, size), detail: 1, lumpiness: 0.3f, stage.Rng.Next(),
                    direction => leaves * (1.1f - 0.6f * direction.Y));
                stage.Solid.Glow = 0;
            }
        }
    }

    /// <summary>Where ships once paid, at the far end of the footbridge: small turrets around a pointed hat.</summary>
    static void BuildCustomsTower(Stage stage, Vector3 at)
    {
        var mesh = stage.Solid;
        mesh.At(at, yawDegrees: 0, scale: 1, () =>
        {
            mesh.Glow = 0.22f;
            mesh.Box(new(0, 5.5f, 0), new(4.4f, 11, 4.4f), Sandstone);
            mesh.Glow = 0;
            mesh.Tube(new(0, 11, 0), new(0, 18.5f, 0), 2.9f, 0, 4, Slate);
            foreach (float x in new[] { -2.1f, 2.1f })
            {
                mesh.Tube(new(x, 9.8f, 2.1f), new(x, 12, 2.1f), 0.65f, 0.65f, 6, SandstoneDark);
                mesh.Tube(new(x, 12, 2.1f), new(x, 14.6f, 2.1f), 0.8f, 0, 6, Slate);
            }
            mesh.Glow = 1.1f;
            mesh.Tube(new(0, 8.6f, 2.2f), new(0, 8.6f, 2.3f), 0.95f, 0.95f, 16, Hex(0xFFEFC8));      // the clock
            mesh.Box(new(0, 5.2f, 2.2f), new(0.7f, 1.3f, 0.1f), WarmLight);
            mesh.Glow = 0;
        });
        ClockHands.Add(stage, at + new Vector3(0, 8.6f, 2.32f), radius: 0.95f, width: 0.15f);
    }

    static void BuildGables(Stage stage)
    {
        (float Width, int Floors, uint Plaster, uint Timber)[] houses =
        [
            (6.8f, 3, 0xD9CDB4, 0x5A2F28), (5.4f, 4, 0xC9C6BC, 0x4A4348), (7.6f, 3, 0xE4D8C2, 0x7A2E2A),
            (4.6f, 3, 0xD8C9A8, 0x3A2A26), (5.0f, 3, 0xCFC2AE, 0x6A3A2C), (7.8f, 4, 0xE4D8C2, 0x4A2622),
        ];
        float x = -15;
        foreach (var (width, floors, plaster, timber) in houses)
        {
            GabledHouse.Add(stage, new(x + width / 2, Street, -95), width, floors, Hex(plaster), Hex(timber));
            x += width + 0.15f;
        }
    }

    /// <summary>White walls with red corners, and a slim octagonal tower under a green copper hat.</summary>
    static void BuildChapel(Stage stage, Vector3 at)
    {
        var mesh = stage.Solid;
        mesh.At(at, yawDegrees: 0, scale: 1, () =>
        {
            mesh.Glow = 0.24f;
            mesh.Box(new(5, 3.4f, 0), new(11, 6.8f, 7), Hex(0xE0D2BC));
            mesh.Tube(new(-2.4f, 0, 1), new(-2.4f, 15, 1), 1.7f, 1.5f, 8, Sandstone);
            foreach (float y in new[] { 7.2f, 11, 14.8f })
                mesh.Tube(new(-2.4f, y, 1), new(-2.4f, y + 0.4f, 1), 1.95f, 1.95f, 8, Hex(0xE0C8A8));
            mesh.Tube(new(-2.4f, 15, 1), new(-2.4f, 23, 1), 1.75f, 0, 8, Copper);
            mesh.Glow = 0;
            AddChapelRoof(mesh);
            mesh.Glow = 1.0f;
            for (int i = 0; i < 4; i++)
                AddPointedWindow(mesh, new(1.4f + i * 2.5f, 2.0f, 3.56f), width: 0.95f, height: 3.2f);
            mesh.Glow = 0;
        });
    }

    /// <summary>Two slopes of slate, and a triangle of wall under them at either end.</summary>
    static void AddChapelRoof(MeshBuilder mesh)
    {
        const float eaves = 6.8f;           // meters
        const float ridge = 11.6f;
        foreach (float z in new[] { -3.7f, 3.7f })
        {
            mesh.Quad(new(-0.7f, eaves, z), new(10.7f, eaves, z), new(10.7f, ridge, 0), new(-0.7f, ridge, 0),
                Slate);
        }
        mesh.Glow = 0.24f;
        foreach (float x in new[] { -0.5f, 10.5f })
            mesh.Tri(new(x, eaves, -3.5f), new(x, eaves, 3.5f), new(x, ridge - 0.15f, 0), Hex(0xE0D2BC));
        mesh.Glow = 0;
    }

    static void AddPointedWindow(MeshBuilder mesh, Vector3 sill, float width, float height, Vector3? color = null)
    {
        var glass = color ?? WarmLight;
        var half = new Vector3(width / 2, 0, 0);
        var shoulder = new Vector3(0, height * 0.72f, 0);
        mesh.Quad(sill - half, sill + half, sill + half + shoulder, sill - half + shoulder, glass);
        mesh.Tri(sill - half + shoulder, sill + half + shoulder, sill + new Vector3(0, height, 0), glass);
    }

    /// <summary>
    /// A square tower that becomes an octagon and then a crown of stone, with a lantern on top. Gothic builders made
    /// each floor lighter than the one below, and everything that ends, ends in a point.
    /// </summary>
    static void BuildCathedral(Stage stage, Vector3 at)
    {
        var mesh = stage.Solid;
        mesh.At(at, yawDegrees: 0, scale: 1, () =>
        {
            mesh.Glow = 0.34f;
            mesh.Box(new(0, 8, 0), new(8.4f, 16, 8.4f), Sandstone);
            foreach (float y in new[] { 5.5f, 11, 16 })
                mesh.Box(new(0, y, 0), new(9.0f, 0.5f, 9.0f), Sandstone * 1.15f);
            AddPinnacles(mesh, count: 4, radius: 5.7f, foot: 12, height: 9.5f, thickness: 0.75f, turn: MathF.PI / 4);

            mesh.Glow = 0.46f;
            // Turned by half a side, so that a flat side of the octagon faces the river and not a corner.
            mesh.At(Matrix4x4.CreateRotationY(MathF.PI / 8), () =>
                mesh.Tube(new(0, 16, 0), new(0, 25, 0), 4.1f, 3.7f, 8, Sandstone));
            AddPinnacles(mesh, count: 8, radius: 3.9f, foot: 22, height: 6.5f, thickness: 0.42f,
                turn: MathF.PI / 8);        // on the corners, clear of the windows
            mesh.Glow = 0.38f;
            mesh.Tube(new(0, 25, 0), new(0, 29, 0), 3.3f, 1.3f, 8, Sandstone);
            mesh.Tube(new(0, 29, 0), new(0, 32, 0), 1.1f, 1.0f, 8, Sandstone);
            mesh.Tube(new(0, 32, 0), new(0, 36.5f, 0), 1.25f, 0, 8, SandstoneDark);

            // Tall dark openings, and the nave behind.
            mesh.Glow = 0;
            foreach (float x in new[] { -1.9f, 1.9f })
            {
                AddPointedWindow(mesh, new(x, 6.4f, 4.35f), width: 1.3f, height: 3.9f, Hex(0x2A1C22));
                AddPointedWindow(mesh, new(x, 11.8f, 4.35f), width: 1.3f, height: 3.7f, Hex(0x2A1C22));
            }
            mesh.Glow = 0.9f;
            AddPointedWindow(mesh, new(0, 17.4f, 3.95f), width: 1.4f, height: 5.8f);
            mesh.Glow = 0.16f;
            mesh.Box(new(14, 6, -2), new(20, 12, 9), Sandstone);
            mesh.Glow = 0;
            mesh.Quad(new(4, 12, 3), new(24.5f, 12, 3), new(24, 19, -2), new(4, 19, -2), Slate);
            mesh.Glow = 0.8f;
            for (int i = 0; i < 6; i++)
                AddPointedWindow(mesh, new(6.5f + i * 3.1f, 3.5f, 2.6f), width: 1.2f, height: 6.5f);
            mesh.Glow = 0;
        });
    }

    static void AddPinnacles(MeshBuilder mesh, int count, float radius, float foot, float height, float thickness,
        float turn)
    {
        for (int i = 0; i < count; i++)
        {
            var root = OnCircle(turn + i * MathF.Tau / count, radius, foot);
            var middle = root + new Vector3(0, height * 0.55f, 0);
            var tip = root + new Vector3(0, height, 0);
            // A stone bracket under it, because half of it stands outside the wall.
            mesh.Tube(root, root - new Vector3(0, thickness * 3, 0), thickness, 0, 4, Sandstone * 0.85f);
            mesh.Tube(root, middle, thickness, thickness * 0.9f, 4, Sandstone);
            mesh.Tube(middle, tip, thickness * 1.15f, 0, 4, Sandstone * 1.1f);
        }
    }
}
