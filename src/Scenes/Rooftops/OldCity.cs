using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Rooftops;

/// <summary>
/// The rest of town: rows of brick houses and workshops, one behind the other, each a little paler in the haze. Nobody
/// sees a street, so there is none. Every house simply goes down until the one in front hides it.
/// </summary>
static class OldCity
{
    const float Bottom = -26;               // meters; far enough down

    static readonly Vector3[] Bricks = [Hex(0x5E3E38), Hex(0x684840), Hex(0x5C4242), Hex(0x6A5650), Hex(0x4F4A50)];
    static readonly Vector3 Slate = Hex(0x3C444D);
    static readonly Vector3 LitWindow = Hex(0xFFA550);
    static readonly Vector3 DarkWindow = Hex(0x222A32);

    public static void Add(Stage stage)
    {
        //                Z   lowest and highest roof, width of a house, windows
        AddRow(stage, -21, -4.5f, -0.5f, width: 9, hasWindows: true);
        AddRow(stage, -33, -3.0f, 2.0f, width: 10, hasWindows: true);
        AddRow(stage, -47, -1.0f, 4.0f, width: 11, hasWindows: true);
        AddRow(stage, -66, 0.0f, 6.0f, width: 13, hasWindows: true);
        AddRow(stage, -90, 2.0f, 8.0f, width: 15, hasWindows: false);
        AddRow(stage, -125, 3.0f, 10.0f, width: 19, hasWindows: false);
        AddRow(stage, -170, 4.0f, 12.0f, width: 24, hasWindows: false);

        AddGasometer(stage, new(21, Bottom, -98), radius: 13, height: 41);
        AddFactoryChimney(stage, new(-21, Bottom, -84), height: 49, smokes: true);
        AddFactoryChimney(stage, new(-13.5f, Bottom, -92), height: 43, smokes: false);
        AddFactoryChimney(stage, new(6.5f, Bottom, -118), height: 52, smokes: true);
        AddFactoryChimney(stage, new(47, Bottom, -105), height: 50, smokes: true);
        AddFarTank(stage, new(-5.5f, 1.6f, -47));
        AddFarTank(stage, new(12.5f, 2.2f, -52));
        AddFarTank(stage, new(-36, 4.5f, -66));
        AddFarTank(stage, new(33, 4.8f, -68));
    }

    static void AddRow(Stage stage, float z, float lowest, float highest, float width, bool hasWindows)
    {
        float reach = (36 - z) * 0.72f;             // a little more than the camera sees at this distance
        for (float x = -reach; x < reach;)
        {
            float w = width * stage.Between(0.65f, 1.25f);
            float roof = stage.Between(lowest, highest);
            var foot = new Vector3(x + w / 2, roof, z + stage.Between(-2, 2));
            AddHouse(stage, foot, w * 0.97f, depth: width * 0.8f, hasWindows);
            x += w;
        }
    }

    /// <param name="eaves">Middle of the front wall, at the height where the roof begins.</param>
    static void AddHouse(Stage stage, Vector3 eaves, float width, float depth, bool hasWindows)
    {
        var mesh = stage.Solid;
        var brick = Bricks[stage.Rng.Next(Bricks.Length)].Jitter(stage.Rng, 0.15f);
        float height = eaves.Y - Bottom;
        mesh.Box(eaves - new Vector3(0, height / 2, depth / 2), new(width, height, depth), brick);

        int kind = stage.Rng.Next(4);
        if (kind == 0) AddSawtoothRoof(mesh, eaves, width, depth, brick);
        else if (kind == 1) AddFlatRoof(mesh, eaves, width, depth, brick);
        else AddPitchedRoof(stage, eaves, width, depth, brick);
        if (hasWindows) AddWindows(stage, eaves, width);
    }

    static void AddFlatRoof(MeshBuilder mesh, Vector3 eaves, float width, float depth, Vector3 brick)
    {
        mesh.Box(eaves + new Vector3(0, 0.35f, 0), new(width + 0.3f, 0.7f, 0.5f), brick * 1.15f);
        mesh.Box(eaves + new Vector3(width * 0.2f, 0.9f, -depth / 2), new(width * 0.25f, 1.8f, depth * 0.3f),
            brick * 0.8f);
    }

    static void AddPitchedRoof(Stage stage, Vector3 eaves, float width, float depth, Vector3 brick)
    {
        var mesh = stage.Solid;
        float rise = depth * 0.42f;
        var half = new Vector3(width / 2 + 0.2f, 0, 0);
        var ridge = eaves + new Vector3(0, rise, -depth / 2);
        var back = eaves - new Vector3(0, 0, depth);
        var slate = Slate.Jitter(stage.Rng, 0.18f);
        mesh.Quad(eaves - half, eaves + half, ridge + half, ridge - half, slate);
        mesh.Quad(back - half, back + half, ridge + half, ridge - half, slate);
        mesh.Tri(eaves - half, back - half, ridge - half, brick);
        mesh.Tri(eaves + half, back + half, ridge + half, brick);

        // The chimneys stand where two houses meet, on the party wall.
        foreach (int side in new[] { -1, 1 })
        {
            if (stage.Rng.NextSingle() < 0.3f) continue;
            var stack = ridge + new Vector3(side * (width / 2 - 0.7f), 0.4f, 0);
            mesh.Box(stack, new(1.0f, 2.2f, 1.6f), brick * 0.9f);
            mesh.Tube(stack + new Vector3(0.2f, 1.1f, 0.4f), stack + new Vector3(0.2f, 1.8f, 0.4f), 0.20f, 0.16f, 5,
                Hex(0x9C5A3C));
            mesh.Tube(stack + new Vector3(-0.2f, 1.1f, 0), stack + new Vector3(-0.2f, 1.7f, 0), 0.20f, 0.16f, 5,
                Hex(0x9C5A3C));
        }
    }

    /// <summary>
    /// The roof of a weaving mill. All the glass faces north, because northern light has no sun in it and makes no
    /// glare on the cloth.
    /// </summary>
    static void AddSawtoothRoof(MeshBuilder mesh, Vector3 eaves, float width, float depth, Vector3 brick)
    {
        int teeth = Math.Max((int)(width / 2.8f), 2);
        float step = width / teeth;
        const float rise = 1.7f;
        var into = new Vector3(0, 0, -depth);
        for (int i = 0; i < teeth; i++)
        {
            var low = eaves + new Vector3(-width / 2 + i * step, 0, 0);
            var end = low + new Vector3(step, 0, 0);
            var tip = end + new Vector3(0, rise, 0);
            mesh.Tri(low, end, tip, brick);
            mesh.Quad(low, tip, tip + into, low + into, Slate);
            mesh.Quad(end, tip, tip + into, end + into, Hex(0x9AA3A0));
        }
    }

    static void AddWindows(Stage stage, Vector3 eaves, float width)
    {
        var mesh = stage.Solid;
        const float step = 1.9f;
        const float floor = 2.7f;
        int columns = (int)((width - 0.8f) / step);
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                bool isLit = stage.Rng.NextSingle() < 0.17f;
                float x = (column - (columns - 1) / 2f) * step;
                var middle = eaves + new Vector3(x, -1.5f - row * floor, 0.06f);
                var side = new Vector3(0.42f, 0, 0);
                var up = new Vector3(0, 0.75f, 0);
                float glow = isLit ? stage.Between(0.4f, 0.9f) : 0;
                var light = isLit ? LitWindow.Jitter(stage.Rng, 0.2f) : DarkWindow;
                // Lower down, the roofs in front would leave no more of a bright window than a yellow line.
                bool isInView = row == 0;
                mesh.Glow = isInView ? glow : 0;
                mesh.Quad(middle - side - up, middle + side - up, middle + side + up, middle - side + up,
                    isInView ? light : DarkWindow);
                mesh.Glow = 0;
            }
        }
    }

    // ---- What sticks out ----------------------------------------------------------------------------------

    static void AddFactoryChimney(Stage stage, Vector3 foot, float height, bool smokes)
    {
        var mesh = stage.Solid;
        Vector3 Up(float share) => foot + new Vector3(0, height * share, 0);
        float Radius(float share) => 1.9f - 0.85f * share;
        var brick = Hex(0x74463A);
        mesh.Tube(foot, Up(1), Radius(0), Radius(1), 12, brick);
        mesh.Tube(Up(0.955f), Up(1.0f), Radius(1) + 0.32f, Radius(1) + 0.40f, 12, brick * 0.8f);
        foreach (float share in new[] { 0.72f, 0.80f, 0.88f })
            mesh.Tube(Up(share), Up(share + 0.006f), Radius(share) + 0.07f, Radius(share) + 0.07f, 12, Slate);
        if (smokes) stage.Smoke.Add(new SmokeSource(Up(1), 3.4f, new(2.6f, 0.35f, 0)));
    }

    /// <summary>
    /// The gas of a whole district was kept in one enormous upside-down bucket, floating in water. It rose and sank
    /// inside this frame, and one could see from the street how much was left for cooking.
    /// </summary>
    static void AddGasometer(Stage stage, Vector3 foot, float radius, float height)
    {
        const int posts = 16;
        var mesh = stage.Solid;
        var iron = Hex(0x3E464C);
        mesh.Tube(foot, foot + new Vector3(0, height * 0.72f, 0), radius * 0.93f, radius * 0.93f, 28, Hex(0x5C5F60));
        var lid = foot + new Vector3(0, height * 0.72f, 0);
        mesh.Tube(lid, lid + new Vector3(0, 1.6f, 0), radius * 0.93f, radius * 0.2f, 28, Hex(0x666A6A));
        for (int i = 0; i < posts; i++)
        {
            float angle = i * MathF.Tau / posts;
            float next = (i + 1) * MathF.Tau / posts;
            mesh.Tube(foot + OnCircle(angle, radius), foot + OnCircle(angle, radius, height), 0.32f, 0.24f, 5, iron);
            foreach (float share in new[] { 0.70f, 0.85f, 1.0f })
            {
                mesh.Tube(foot + OnCircle(angle, radius, height * share), foot + OnCircle(next, radius, height * share),
                    0.17f, 0.17f, 4, iron, caps: false);
            }
            mesh.Tube(foot + OnCircle(angle, radius, height * 0.85f), foot + OnCircle(next, radius, height), 0.06f,
                0.06f, 3, iron, caps: false);
            mesh.Tube(foot + OnCircle(next, radius, height * 0.85f), foot + OnCircle(angle, radius, height), 0.06f,
                0.06f, 3, iron, caps: false);
        }
    }

    /// <summary>The neighbors have water towers too, but from here nobody can count the hoops.</summary>
    static void AddFarTank(Stage stage, Vector3 foot)
    {
        var mesh = stage.Solid;
        var wood = Hex(0x54423A);
        for (int i = 0; i < 4; i++)
        {
            float angle = (i + 0.5f) * MathF.Tau / 4;
            mesh.Tube(foot + OnCircle(angle, 1.5f, -4), foot + OnCircle(angle, 1.3f, 2.4f), 0.13f, 0.13f, 4, Slate);
        }
        mesh.Tube(foot + new Vector3(0, 2.4f, 0), foot + new Vector3(0, 5.2f, 0), 1.75f, 1.65f, 14, wood);
        mesh.Tube(foot + new Vector3(0, 5.2f, 0), foot + new Vector3(0, 6.4f, 0), 1.95f, 0, 14, wood * 0.8f);
    }
}
