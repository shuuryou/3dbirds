using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Frankfurt;

/// <summary>
/// The old iron footbridge over the Main, simplified. Its outline is a chain hung over two towers in the river; the
/// lattice below keeps it stiff. Everything is worked out from a distance along the bridge, 0 on our bank.
/// </summary>
sealed class IronFootbridge
{
    // Meters
    const float DeckHeight = 5.0f;
    const float HalfWidth = 1.9f;
    const float PanelLength = 2.35f;
    const float TowerRise = 6.4f;           // of the chain above the deck
    const float LowestRise = 1.35f;
    const float WaterBed = -3.5f;

    // As shares of the length
    const float FirstTower = 0.27f;
    const float SecondTower = 0.73f;

    static readonly Vector3 Iron = Hex(0x5C7A78);
    static readonly Vector3 Sandstone = Hex(0x8A6458);
    static readonly Vector3 LampLight = Hex(0xFFCB80);

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly Vector3 _start;
    readonly Vector3 _end;
    readonly Vector3 _across;

    IronFootbridge(Stage stage, Vector3 start, Vector3 end)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _start = start;
        _end = end;
        _across = Vector3.Normalize(Vector3.Cross(end - start, Vector3.UnitY)) * HalfWidth;
    }

    /// <param name="start">Middle of the near end, on the ground.</param>
    /// <param name="end">Middle of the far end, in the water just in front of the quay over there.</param>
    public static void Add(Stage stage, Vector3 start, Vector3 end, List<Perch> perches)
    {
        var bridge = new IronFootbridge(stage, start, end);
        bridge.BuildLattice();
        bridge.BuildTower(FirstTower);
        bridge.BuildTower(SecondTower);
        bridge.BuildStairs(perches);
        bridge.BuildFarStairs();
        bridge.AddPerches(perches);
    }

    /// <summary>The deck rises a little toward the middle, so that ships fit under it.</summary>
    Vector3 Deck(float along, float side = 0)
    {
        float rise = DeckHeight + 1.2f * 4 * along * (1 - along);
        return Vector3.Lerp(_start, _end, along) + _across * side + new Vector3(0, rise, 0);
    }

    /// <summary>How high the chain hangs above the deck: a parabola between the towers, half a one beside.</summary>
    static float ChainRise(float along)
    {
        float fromMiddle = MathF.Abs(along - 0.5f);
        float halfSpan = SecondTower - 0.5f;
        float sag = fromMiddle < halfSpan
            ? fromMiddle / halfSpan
            : (0.5f - fromMiddle) / (0.5f - halfSpan);
        return LowestRise + (TowerRise - LowestRise) * sag * sag;
    }

    Vector3 Chain(float along, float side) => Deck(along, side) + new Vector3(0, ChainRise(along), 0);

    void BuildLattice()
    {
        int panels = (int)(Vector3.Distance(_start, _end) / PanelLength);
        for (int panel = 0; panel < panels; panel++)
        {
            float from = panel / (float)panels;
            float to = (panel + 1) / (float)panels;
            _mesh.Quad(Deck(from, -1), Deck(from, 1), Deck(to, 1), Deck(to, -1), Hex(0x3C4444));
            foreach (int side in new[] { -1, 1 })
            {
                AddBar(Deck(from, side), Deck(to, side), 0.14f);
                AddBar(Chain(from, side), Chain(to, side), 0.12f);
                AddBar(Deck(from, side), Chain(from, side), 0.07f);
                AddBar(Deck(from, side), Chain(to, side), 0.04f);
                AddBar(Chain(from, side), Deck(to, side), 0.04f);
                if (panel % 3 == 1) HangLamp(Deck(from, side) + new Vector3(0, 0.75f, 0));
            }
        }
    }

    void AddBar(Vector3 from, Vector3 to, float radius) =>
        _mesh.Tube(from, to, radius, radius, 4, Iron, caps: false);

    void HangLamp(Vector3 at)
    {
        _mesh.Glow = 2.6f;
        _mesh.Ball(at, new Vector3(0.13f), detail: 1, LampLight);
        _mesh.Glow = 0;
    }

    /// <summary>A stone pier in the river, pointed toward the current, and an iron gate on top.</summary>
    void BuildTower(float along)
    {
        var foot = Deck(along) with { Y = WaterBed };
        float height = Deck(along).Y - 0.3f - WaterBed;
        _mesh.At(foot, yawDegrees: 0, scale: 1, () =>
        {
            _mesh.Tube(Vector3.Zero, new(0, height, 0), 3.4f, 2.9f, 6, Sandstone);
            _mesh.Tube(new(0, height - 0.5f, 0), new(0, height, 0), 3.1f, 3.1f, 6, Sandstone * 0.8f);
        });
        foreach (int side in new[] { -1, 1 })
        {
            var top = Chain(along, side) + new Vector3(0, 0.5f, 0);
            AddBar(Deck(along, side), top, 0.24f);
            _mesh.Tube(top, top + new Vector3(0, 1.1f, 0), 0.26f, 0, 4, Iron);
        }
        AddBar(Chain(along, -1), Chain(along, 1), 0.16f);
        AddBar(Chain(along, -1) - new Vector3(0, 1.2f, 0), Chain(along, 1) - new Vector3(0, 1.2f, 0), 0.10f);
    }

    /// <summary>The block on our bank that carries the end of the bridge, and the steps down to the quay.</summary>
    void BuildStairs(List<Perch> perches)
    {
        const float halfBlock = 2.5f;
        const float depth = 3.0f;
        const int steps = 19;
        const float run = 0.36f;
        const float stairWidth = 2.0f;
        var block = _start + new Vector3(0, DeckHeight / 2, depth / 2 - 0.4f);
        _mesh.Box(block, new(halfBlock * 2, DeckHeight, depth), Sandstone);
        for (float y = 0.5f; y < DeckHeight; y += 0.55f)        // the joints between the courses of stone
            _mesh.Box(block with { Y = y }, new(halfBlock * 2 + 0.03f, 0.04f, depth + 0.03f), Sandstone * 0.7f);
        _mesh.Box(block with { Y = DeckHeight - 0.02f }, new(halfBlock * 2 + 0.4f, 0.26f, depth + 0.4f),
            Sandstone * 1.12f);

        float rise = DeckHeight / (steps + 1);
        float left = _start.X + halfBlock;
        float front = _start.Z + depth - 0.4f;
        for (int step = 0; step < steps; step++)
        {
            float height = DeckHeight - (step + 1) * rise;
            var center = new Vector3(left + (step + 0.5f) * run, height / 2, front - stairWidth / 2 - 0.1f);
            _mesh.Box(center, new(run, height, stairWidth), Sandstone.Jitter(_stage.Rng, 0.10f));
            var tread = new Vector3(run + 0.05f, 0.06f, stairWidth + 0.08f);
            float top = height + tread.Y / 2;
            // Clearly above the stone: where two surfaces are equally high, they flicker.
            _mesh.Box(center with { Y = height }, tread, Sandstone * 1.25f);
            if (step % 2 == 0)
                perches.Add(new Perch(new(center.X, top, front - _stage.Between(0.35f, 1.4f)), Vector3.UnitY));
        }
        AddCellar(new(_start.X - 0.3f, 0, front + 0.03f));
        AddBanister(new(left, DeckHeight, front - stairWidth), new(left + steps * run, 0.2f, front - stairWidth));

        for (float x = -halfBlock + 0.3f; x < halfBlock; x += 0.75f)
            perches.Add(new Perch(new(_start.X + x, DeckHeight + 0.11f, front - 0.1f), Vector3.UnitZ));
        var middle = new Vector3(_start.X + 1.5f, 2.2f, front - depth / 2);
        _stage.Obstacles.Add(new Obstacle(middle, new(5.0f, 3.2f, 1.8f)));
    }

    /// <summary>
    /// The far end rests on a block in the river, right in front of the quay wall, so that the tram can pass behind
    /// it. From there the steps lead down along the wall. The lamps on the quay light the stone: that is the glow.
    /// </summary>
    void BuildFarStairs()
    {
        const float quay = 1.05f;           // height of the coping over there, in meters
        const float halfBlock = 2.5f;
        const float depth = 2.6f;
        const int steps = 16;
        const float run = 0.42f;
        const float stairWidth = 1.7f;
        const float landing = 1.6f;
        float front = _end.Z + 0.6f;
        float back = front - depth;
        float right = _end.X + halfBlock;
        float middle = back + stairWidth / 2;

        // Everything stands on the bed of the river. The function takes the height of the top.
        void AddStone(float left, float width, float top, float z, float thickness, Vector3 color) =>
            _mesh.Box(new(left + width / 2, (top + WaterBed) / 2, z), new(width, top - WaterBed, thickness), color);

        _mesh.Glow = 0.30f;
        AddStone(_end.X - halfBlock, halfBlock * 2, DeckHeight, (front + back) / 2, depth, Sandstone);
        _mesh.Box(new(_end.X, DeckHeight, (front + back) / 2), new(halfBlock * 2 + 0.4f, 0.26f, depth + 0.3f),
            Sandstone * 1.25f);
        for (int step = 0; step < steps; step++)
        {
            float top = float.Lerp(DeckHeight, quay, (step + 1f) / steps);
            AddStone(right + step * run, run, top, middle, stairWidth, Sandstone * 0.85f);
            var tread = new Vector3(right + (step + 0.5f) * run, top, middle);
            _mesh.Box(tread, new(run + 0.05f, 0.09f, stairWidth + 0.12f), Sandstone * 1.4f);
        }
        float foot = right + steps * run;
        AddStone(foot, landing, quay, middle, stairWidth + 0.12f, Sandstone);
        _mesh.Glow = 0;

        float rail = back + stairWidth;
        AddBanister(new(right, DeckHeight, rail), new(foot, quay, rail));
        AddBanister(new(foot, quay, rail), new(foot + landing, quay, rail));
        AddBanister(new(_end.X - halfBlock, DeckHeight, back), new(right, DeckHeight, back));
    }

    /// <summary>A vault under the bridge, where the city keeps its brooms, with a light above the door.</summary>
    void AddCellar(Vector3 threshold)
    {
        const int arcs = 10;
        const float radius = 1.05f;
        const float springing = 1.7f;       // height at which the arch begins
        var dark = Hex(0x15131A);
        Vector3 OnArch(int i, float size) => threshold + new Vector3(
            MathF.Cos(i * MathF.PI / arcs) * size, springing + MathF.Sin(i * MathF.PI / arcs) * size, 0);

        _mesh.Quad(OnArch(0, radius) with { Y = 0 }, OnArch(0, radius), OnArch(arcs, radius),
            OnArch(arcs, radius) with { Y = 0 }, dark);
        for (int i = 0; i < arcs; i++)
        {
            _mesh.Tri(threshold + new Vector3(0, springing, 0), OnArch(i, radius), OnArch(i + 1, radius), dark);
            // Wedge-shaped stones hold each other up.
            var forward = new Vector3(0, 0, 0.05f);
            _mesh.Quad(OnArch(i, radius) + forward, OnArch(i + 1, radius) + forward, OnArch(i + 1, 1.42f) + forward,
                OnArch(i, 1.42f) + forward, (Sandstone * 1.15f).Jitter(_stage.Rng, 0.14f));
        }
        for (float x = -0.9f; x <= 0.95f; x += 0.2f)
            AddBar(threshold + new Vector3(x, 0, 0.03f), threshold + new Vector3(x, 1.75f, 0.03f), 0.02f);

        var lantern = threshold + new Vector3(0, 3.55f, 0.35f);
        AddBar(lantern + new Vector3(0, 0.25f, 0), lantern + new Vector3(0, 0.25f, -0.4f), 0.03f);
        _mesh.Glow = 2.4f;
        _mesh.Tube(lantern - new Vector3(0, 0.2f, 0), lantern + new Vector3(0, 0.12f, 0), 0.10f, 0.15f, 6, LampLight);
        _mesh.Glow = 0;
        var hat = lantern + new Vector3(0, 0.12f, 0);
        _mesh.Tube(hat, hat + new Vector3(0, 0.15f, 0), 0.20f, 0.05f, 6, Iron * 0.5f);
        _stage.Lamps.Add(new Lamp(lantern, LampLight, Power: 16, Reach: 12, Halo: 1.1f));
    }

    void AddBanister(Vector3 top, Vector3 bottom)
    {
        var up = new Vector3(0, 1.0f, 0);
        AddBar(top + up, bottom + up, 0.045f);
        for (int post = 0; post <= 8; post++)
        {
            var foot = Vector3.Lerp(top, bottom, post / 8f);
            AddBar(foot, foot + up, 0.03f);
        }
    }

    /// <summary>On the iron, as far as we can still make out a bird.</summary>
    void AddPerches(List<Perch> perches)
    {
        float length = Vector3.Distance(_start, _end);
        for (float distance = 1; distance < 19; distance += 0.9f)
        {
            var spot = Chain(distance / length, side: 1) + new Vector3(0, 0.12f, 0);
            perches.Add(new Perch(spot, Vector3.UnitY));
        }
    }
}
