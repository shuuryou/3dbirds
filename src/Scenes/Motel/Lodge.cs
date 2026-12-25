using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Motel;

/// <summary>
/// The motel: an office that is lit day and night, and three rooms under a roof that looks as if it wanted to take off,
/// as roofs did around 1955. One guest has not gone to bed yet. The front wall stands at Z = 0.
/// </summary>
static class Lodge
{
    const float RoomsLeft = -21.6f;
    const float OfficeLeft = -10.4f;
    const float OfficeRight = -4.9f;
    const float Depth = 5.5f;
    const float WallHeight = 2.7f;
    const float RoofFront = 1.9f;                   // Z of the edge of the roof
    const float RoofFrontHeight = 3.45f;
    const float RoofBackHeight = 2.75f;
    const float OfficeHeight = 3.75f;
    const float RoomWidth = (OfficeLeft - RoomsLeft) / 3;

    static readonly Vector3 Stucco = Hex(0xD9B79A);
    static readonly Vector3 Turquoise = Hex(0x3F9A96);
    static readonly Vector3 Coral = Hex(0xCF6A50);
    static readonly Vector3 Mustard = Hex(0xCB9438);
    static readonly Vector3 RoofColor = Hex(0x6E4A44);
    static readonly Vector3 Trim = Hex(0xEDE0CC);
    static readonly Vector3 LampLight = Hex(0xFFB45C);
    static readonly Vector3 DarkGlass = Hex(0x34405A);
    static readonly Vector3 Pink = Hex(0xFF3E8A);

    public static void Add(Stage stage, List<Perch> perches)
    {
        var mesh = stage.Solid;
        BuildRooms(mesh);
        BuildRoof(stage, perches);
        BuildOffice(stage, perches);
        PutOutChairs(mesh);
        stage.Lamps.Add(new Lamp(new(-7.8f, 1.5f, 2.6f), LampLight, 5.5f, Reach: 10));
        stage.Lamps.Add(new Lamp(new(-15.5f, 3.0f, 3.0f), Pink, 9, Reach: 11));
        stage.Obstacles.Add(new Obstacle(new(-16.2f, 1.2f, -1.8f), new(6.2f, 2.4f, 4.2f)));
        stage.Obstacles.Add(new Obstacle(new(-7.6f, 1.5f, -2.6f), new(3.2f, 2.6f, 3.2f)));
    }

    // ---- The rooms ----------------------------------------------------------------------------------------

    static void BuildRooms(MeshBuilder mesh)
    {
        float middle = (RoomsLeft + OfficeLeft) / 2;
        float width = OfficeLeft - RoomsLeft;
        mesh.Box(new(middle, WallHeight / 2, -Depth / 2), new(width, WallHeight, Depth), Stucco);
        mesh.Box(new(middle, 0.42f, 0.02f), new(width, 0.84f, 0.06f), Turquoise * 0.8f);
        mesh.Box(new(middle, 0.86f, 0.05f), new(width, 0.05f, 0.08f), Trim);
        mesh.Box(new(middle, 0.06f, 0.95f), new(width, 0.12f, 1.9f), Hex(0xA99686));             // the walk in front

        Vector3[] doors = [Coral, Mustard, Turquoise];
        for (int room = 0; room < 3; room++)
        {
            float left = RoomsLeft + room * RoomWidth;
            AddDoor(mesh, left + 0.95f, doors[room]);
            AddWindow(mesh, left + 2.55f, isLit: room == 1);
            AddCooler(mesh, left + 2.55f);
        }
    }

    static void AddDoor(MeshBuilder mesh, float x, Vector3 paint)
    {
        mesh.Box(new(x, 1.13f, 0.04f), new(1.10f, 2.22f, 0.10f), Trim);
        mesh.Box(new(x, 1.10f, 0.08f), new(0.92f, 2.08f, 0.08f), paint);
        mesh.Tube(new(x, 1.62f, 0.12f), new(x, 1.62f, 0.14f), 0.16f, 0.16f, 12, DarkGlass);      // a porthole
        mesh.Ball(new(x + 0.34f, 1.05f, 0.16f), new(0.045f), detail: 0, Hex(0xD8C27A));
        mesh.Glow = 1.4f;
        mesh.Ball(new(x + 0.78f, 2.0f, 0.12f), new(0.08f, 0.12f, 0.08f), detail: 1, LampLight);
        mesh.Glow = 0;
    }

    static void AddWindow(MeshBuilder mesh, float x, bool isLit)
    {
        mesh.Box(new(x, 1.62f, 0.03f), new(1.56f, 1.12f, 0.10f), Trim);
        if (!isLit)
        {
            mesh.Box(new(x, 1.62f, 0.07f), new(1.40f, 0.96f, 0.06f), DarkGlass);
            foreach (int side in new[] { -1, 1 })
                mesh.Box(new(x + side * 0.52f, 1.62f, 0.09f), new(0.34f, 0.94f, 0.04f), Hex(0x8A7A78));
        }
        else
        {
            mesh.Glow = 1.0f;
            mesh.Box(new(x, 1.62f, 0.07f), new(1.40f, 0.96f, 0.06f), LampLight);
            mesh.Glow = 0.35f;
            for (int slat = 0; slat < 11; slat++)
                mesh.Box(new(x, 1.19f + slat * 0.085f, 0.11f), new(1.38f, 0.026f, 0.02f), Hex(0xB4783C));
            mesh.Glow = 0;
        }
        mesh.Box(new(x, 1.62f, 0.12f), new(0.05f, 0.98f, 0.04f), Trim);
        mesh.Box(new(x, 1.04f, 0.14f), new(1.66f, 0.07f, 0.20f), Trim);
    }

    /// <summary>The air conditioner. It drips, it hums, and nobody sleeps without it.</summary>
    static void AddCooler(MeshBuilder mesh, float x)
    {
        mesh.Box(new(x, 0.68f, 0.18f), new(0.86f, 0.46f, 0.36f), Hex(0xB9B2A8));
        for (int slat = 0; slat < 5; slat++)
            mesh.Box(new(x, 0.52f + slat * 0.075f, 0.37f), new(0.74f, 0.025f, 0.02f), Hex(0x6E6863));
    }

    static void PutOutChairs(MeshBuilder mesh)
    {
        (float X, float Yaw, Vector3 Paint)[] chairs =
            [(-18.6f, 12, Coral), (-15.0f, -14, Turquoise), (-14.1f, 16, Mustard)];
        foreach (var (x, yaw, paint) in chairs)
            mesh.At(new Vector3(x, 0.12f, 1.05f), yaw, scale: 1, () => AddChair(mesh, paint));
    }

    /// <summary>A steel chair with a back like a scallop shell, on one bent tube that rocks a little.</summary>
    static void AddChair(MeshBuilder mesh, Vector3 paint)
    {
        mesh.Ball(new(0, 0.46f, 0), new(0.32f, 0.05f, 0.30f), detail: 1, paint);
        mesh.At(Matrix4x4.CreateRotationX(-0.28f) * Matrix4x4.CreateTranslation(0, 0.80f, -0.30f), () =>
            mesh.Ball(default, new(0.34f, 0.38f, 0.045f), detail: 1, paint));
        foreach (int side in new[] { -1, 1 })
        {
            Vector3[] tube = [new(side * 0.33f, 0.70f, -0.28f), new(side * 0.35f, 0.70f, 0.26f),
                new(side * 0.33f, 0.04f, 0.28f),
                new(side * 0.33f, 0.03f, -0.34f)];
            for (int i = 0; i < tube.Length - 1; i++)
                mesh.Tube(tube[i], tube[i + 1], 0.024f, 0.024f, 5, Trim);
        }
    }

    // ---- The roof -----------------------------------------------------------------------------------------

    static void BuildRoof(Stage stage, List<Perch> perches)
    {
        var mesh = stage.Solid;
        const float left = RoomsLeft - 0.6f;
        const float right = OfficeLeft + 0.05f;
        const float back = -Depth - 0.4f;
        var thickness = new Vector3(0, 0.22f, 0);
        Vector3 frontLeft = new(left, RoofFrontHeight, RoofFront), frontRight = new(right, RoofFrontHeight, RoofFront);
        Vector3 backLeft = new(left, RoofBackHeight, back), backRight = new(right, RoofBackHeight, back);

        mesh.Quad(frontLeft, frontRight, backRight, backLeft, RoofColor);
        mesh.Quad(frontLeft - thickness, frontRight - thickness, backRight - thickness, backLeft - thickness,
            Trim * 0.8f);
        mesh.Quad(frontLeft, frontRight, frontRight - thickness, frontLeft - thickness, Trim);
        mesh.Quad(frontLeft, backLeft, backLeft - thickness, frontLeft - thickness, Trim);
        // Posts that lean outward, in pairs, like the legs of a table from the same years.
        for (int post = 0; post <= 3; post++)
        {
            float x = left + 0.7f + post * (right - left - 1.6f) / 3;
            foreach (int side in new[] { -1, 1 })
                mesh.Tube(new(x, 0.1f, 1.6f), new(x + side * 0.34f, RoofFrontHeight - 0.2f, 1.6f), 0.035f, 0.045f, 6,
                    Trim);
        }

        // On the sheet the birds take the very edge first, because that is where the warmth of the neon rises.
        var facing = Vector3.UnitZ;
        for (float x = left + 0.5f; x < right - 0.3f; x += 0.78f)
        {
            perches.Add(new Perch(new(x, RoofFrontHeight, RoofFront - 0.10f), facing));
            float share = stage.Between(0.25f, 0.8f);
            perches.Add(new Perch(Vector3.Lerp(new(x + 0.3f, RoofFrontHeight, RoofFront),
                new(x + 0.3f, RoofBackHeight, back),
                share), Vector3.UnitY));
        }
        Neon.Add(stage, [new(left + 0.1f, 0), new((left + right) / 2, 0), new(right - 0.1f, 0)], isClosed: false, Pink,
            Matrix4x4.CreateTranslation(0, RoofFrontHeight - 0.11f, RoofFront + 0.07f), Neon.Steady, halo: 0.36f);
    }

    // ---- The office ---------------------------------------------------------------------------------------

    /// <summary>A box with a stepped front wall, and a big window with a real little room behind it.</summary>
    static void BuildOffice(Stage stage, List<Perch> perches)
    {
        var mesh = stage.Solid;
        const float front = 0.5f;
        const float middle = (OfficeLeft + OfficeRight) / 2;
        const float width = OfficeRight - OfficeLeft;
        const float windowLeft = OfficeLeft + 0.45f;
        const float windowRight = OfficeRight - 1.75f;
        const float sill = 0.80f;
        const float lintel = 2.45f;

        void Wall(float left, float right, float bottom, float top) =>
            mesh.Box(new((left + right) / 2, (bottom + top) / 2, front - 0.15f), new(right - left, top - bottom, 0.3f),
                Stucco);

        // The front, with a hole in it: what is left of, right of, below and above the window.
        Wall(OfficeLeft, windowLeft, 0, OfficeHeight);
        Wall(windowRight, OfficeRight, 0, OfficeHeight);
        Wall(windowLeft, windowRight, 0, sill);
        Wall(windowLeft, windowRight, lintel, OfficeHeight);
        mesh.Box(new(middle, OfficeHeight / 2 - 0.1f, -Depth / 2 - 1.0f),
            new(width, OfficeHeight - 0.3f, Depth - 0.4f), Stucco);
        mesh.Box(new(OfficeLeft + 0.1f, OfficeHeight / 2, -0.6f), new(0.2f, OfficeHeight, 1.6f), Stucco);
        mesh.Box(new(OfficeRight - 0.1f, OfficeHeight / 2, -0.6f), new(0.2f, OfficeHeight, 1.6f), Stucco);
        mesh.Box(new(middle, OfficeHeight - 0.25f, -0.6f), new(width - 0.1f, 0.2f, 1.9f), RoofColor);

        // The stepped wall on top.
        mesh.Box(new(middle, OfficeHeight + 0.21f, front - 0.15f), new(width * 0.62f, 0.42f, 0.3f), Stucco);
        mesh.Box(new(middle, OfficeHeight + 0.60f, front - 0.15f), new(width * 0.30f, 0.38f, 0.3f), Stucco);
        AddCoping(mesh, perches, OfficeLeft, middle - width * 0.31f, OfficeHeight, front);
        AddCoping(mesh, perches, middle + width * 0.31f, OfficeRight, OfficeHeight, front);
        AddCoping(mesh, perches, middle - width * 0.31f, middle - width * 0.15f, OfficeHeight + 0.42f, front);
        AddCoping(mesh, perches, middle + width * 0.15f, middle + width * 0.31f, OfficeHeight + 0.42f, front);
        AddCoping(mesh, perches, middle - width * 0.15f, middle + width * 0.15f, OfficeHeight + 0.79f, front);

        FurnishOffice(stage, windowLeft, windowRight, sill, lintel);
        mesh.Box(new((windowLeft + windowRight) / 2, sill - 0.03f, front + 0.05f),
            new(windowRight - windowLeft + 0.2f, 0.08f,
            0.22f), Trim);
        mesh.Box(new((windowLeft + windowRight) / 2, (sill + lintel) / 2, front), new(0.05f, lintel - sill, 0.05f),
            Trim);
        AddOfficeDoor(mesh, OfficeRight - 0.92f, front);
    }

    static void AddCoping(MeshBuilder mesh, List<Perch> perches, float left, float right, float height, float front)
    {
        mesh.Box(new((left + right) / 2, height + 0.04f, front - 0.15f), new(right - left + 0.08f, 0.08f, 0.4f),
            Turquoise);
        int seats = Math.Max(1, (int)((right - left) / 0.75f));
        for (int seat = 0; seat < seats; seat++)
        {
            float x = float.Lerp(left, right, (seat + 0.5f) / seats);
            perches.Add(new Perch(new(x, height + 0.08f, front - 0.10f), Vector3.UnitZ));
        }
    }

    static void FurnishOffice(Stage stage, float left, float right, float bottom, float top)
    {
        var mesh = stage.Solid;
        const float back = -1.12f;
        float middle = (left + right) / 2;
        mesh.Glow = 0.60f;
        mesh.Quad(new(left - 0.3f, 0, back), new(right + 0.3f, 0, back), new(right + 0.3f, 3, back),
            new(left - 0.3f, 3, back),
            Hex(0xF2B24E));
        mesh.Glow = 0.22f;
        mesh.Box(new(middle + 0.3f, 1.05f, -0.75f), new(1.9f, 0.10f, 0.5f), Hex(0x7A4630));         // the counter
        mesh.Box(new(middle + 0.3f, 0.60f, -0.72f), new(1.8f, 0.85f, 0.4f), Hex(0x3F8480));
        mesh.Box(new(middle + 0.75f, 1.75f, back + 0.04f), new(0.9f, 0.62f, 0.04f), Hex(0x6B4028));    // the key board
        for (int key = 0; key < 8; key++)
        {
            var hook = new Vector3(middle + 0.45f + key % 4 * 0.2f, 1.90f - key / 4 * 0.27f, back + 0.09f);
            if (key != 5) mesh.Box(hook, new(0.05f, 0.15f, 0.02f), Hex(0xE8C76A));             // room 5 is taken
        }
        // Somebody waters this one. A cactus in the desert, in a pot.
        var pot = new Vector3(left + 0.45f, bottom, 0.12f);
        mesh.Tube(pot, pot + new Vector3(0, 0.22f, 0), 0.11f, 0.15f, 10, Coral);
        mesh.Ball(pot + new Vector3(0, 0.42f, 0), new(0.13f, 0.24f, 0.13f), detail: 1, Hex(0x4C7A48));
        mesh.Glow = 1.7f;
        var lamp = new Vector3(middle - 0.35f, top - 0.35f, -0.7f);
        mesh.Ball(lamp, new(0.15f), detail: 1, Hex(0xFFE2A8));
        mesh.Glow = 0.1f;
        const float ceiling = OfficeHeight - 0.35f;
        mesh.Tube(lamp + new Vector3(0, 0.13f, 0), lamp + new Vector3(0, 0.19f, 0), 0.06f, 0.03f, 8, Hex(0x6B4028));
        mesh.Tube(lamp + new Vector3(0, 0.13f, 0), lamp with { Y = ceiling }, 0.016f, 0.016f, 4, Hex(0x6B4028));
        mesh.Glow = 0;

        var fan = new MeshBuilder { Glow = 0.12f };
        for (int blade = 0; blade < 4; blade++)
        {
            fan.At(Matrix4x4.CreateRotationY(blade * MathF.Tau / 4), () =>
                fan.Box(new(0.42f, 0, 0), new(0.62f, 0.02f, 0.15f), Hex(0x6B4028)));
        }
        float hubHeight = top - 0.20f;
        fan.Tube(new(0, -0.05f, 0), new(0, 0.05f, 0), 0.13f, 0.13f, 10, Hex(0x54301E));            // holds the blades
        fan.Tube(new(0, 0, 0), new(0, ceiling - hubHeight, 0), 0.03f, 0.03f, 5, Hex(0x6B4028));
        var hub = Matrix4x4.CreateTranslation(middle + 0.75f, hubHeight, -0.5f);
        stage.Props.Add(new Prop(fan, time => Matrix4x4.CreateRotationY(time * 2.6f) * hub));
    }

    static void AddOfficeDoor(MeshBuilder mesh, float x, float front)
    {
        mesh.Box(new(x, 1.15f, front), new(1.14f, 2.3f, 0.08f), Trim);
        mesh.Glow = 0.75f;
        mesh.Box(new(x, 1.35f, front + 0.03f), new(0.80f, 1.55f, 0.06f), Hex(0xF0B568));
        mesh.Glow = 0;
        mesh.Box(new(x, 0.95f, front + 0.08f), new(0.86f, 0.06f, 0.05f), Hex(0xB9B2A8));
        mesh.Box(new(x, 0.06f, front + 0.55f), new(1.5f, 0.12f, 1.1f), Hex(0xA99686));
        // A small striped awning.
        for (int stripe = 0; stripe < 7; stripe++)
        {
            float left = x - 0.77f + stripe * 0.22f;
            mesh.Quad(new(left, 2.72f, front), new(left + 0.22f, 2.72f, front), new(left + 0.22f, 2.42f, front + 0.85f),
                new(left, 2.42f, front + 0.85f), stripe % 2 == 0 ? Coral : Trim);
        }
    }
}
