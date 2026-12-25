using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Amazon;

/// <summary>
/// A river bank of bare red clay where the parrots of half the forest have breakfast. Why they eat it, nobody knows for
/// sure: for the salt, or against the poison in unripe fruit. The river cuts the wall, and the birds do the rest.
/// </summary>
sealed class ClayLick
{
    const float FirstCorner = 1.7f;         // the stretch of River.OnLeftBank that is bare clay
    const float LastCorner = 7.9f;
    const float Bottom = -2.2f;             // meters, below the water
    const float Lean = 0.6f;                // how far the foot stands out in front of the rim

    const int Columns = 126;                // of the grid that the wall is drawn with
    const int Rows = 50;

    const float LedgeDepth = 0.48f;
    const float HalfLedge = 0.62f;

    // From the rim down: one flood of long ago per layer.
    static readonly Vector3[] Layers =
    [
        Hex(0x6E4A30), Hex(0xB0673A), Hex(0xC98A56), Hex(0xA9532F), Hex(0xBC6F42), Hex(0xD29A66), Hex(0xA65A36),
        Hex(0x8C4A2E), Hex(0x6A3D28),
    ];

    /// <summary>A worn step in the wall. U as in <see cref="WallAt"/>; the rest in meters.</summary>
    readonly record struct Ledge(float U, float Height, float MetersPerU);

    readonly Stage _stage;
    readonly List<Ledge> _ledges = [];

    ClayLick(Stage stage) => _stage = stage;

    /// <summary>Height of the land on top of the wall, away from the edge.</summary>
    public static float RimHeight(float x, float z) =>
        float.Lerp(5.6f, 1.8f, SmoothStep(-9, -30, z)) + 1.1f * Noise(x * 0.16f + 3, z * 0.16f);

    public static void Add(Stage stage, List<Perch> perches)
    {
        var lick = new ClayLick(stage);
        lick.ChooseLedges(perches);
        stage.Solid.AddSurface(Columns, Rows, lick.WallAt, (u, v, _) => ClayColor(u, lick.WallAt(u, v)));
        lick.HangGreeneryOverTheRim();
        // Birds know nothing of walls, only of eggs to fly around. Two large ones inside the bank keep them out of it.
        stage.Obstacles.Add(new Obstacle(new(-18, 2.5f, -12.2f), new(9.5f, 8, 9)));
        stage.Obstacles.Add(new Obstacle(new(-10, 2.5f, -12.2f), new(6, 8, 8)));
    }

    static Vector3 BankAt(float u) => River.OnLeftBank(float.Lerp(FirstCorner, LastCorner, u));

    /// <summary>The length of the bank that belongs to a step of 1 in u, which differs from place to place.</summary>
    static float MetersPerU(float u) => Vector3.Distance(BankAt(u + 0.01f), BankAt(u - 0.01f)) / 0.02f;

    /// <summary>The direction away from the wall, over the water.</summary>
    static Vector3 OutwardAt(float u)
    {
        var along = Vector3.Normalize(BankAt(u + 0.01f) - BankAt(u - 0.01f));
        return new Vector3(-along.Z, 0, along.X);
    }

    /// <param name="u">0 at the left end, 1 at the right end around the corner.</param>
    /// <param name="v">0 at the rim, 1 below the water.</param>
    Vector3 WallAt(float u, float v)
    {
        var bank = BankAt(u);
        float rim = RimHeight(bank.X, bank.Z) + 0.25f;
        float height = float.Lerp(rim, Bottom, v);
        // Buttresses with gullies between them, washed out by the rain; deeper toward the top.
        float buttress = Noise(u * 13 + 0.4f, height * 0.10f) - 0.5f;
        float gully = MathF.Abs(Noise(u * 34, height * 0.16f + 7) - 0.5f) * 2;
        float bites = Noise(u * 60, height * 1.5f) - 0.5f;
        float outward = Lean * v * v + 1.5f * buttress + 0.40f * gully + 0.22f * bites;
        outward -= 1.6f * SmoothStep(0.06f, 0, v);                      // the rim rounds off into the forest floor
        outward += LedgesAt(u, height);
        return bank + OutwardAt(u) * outward + new Vector3(0, height, 0);
    }

    /// <summary>
    /// The wall as it is drawn, which is a little flatter than the formula: between the corners of the grid there is
    /// nothing but flat triangles. Whatever lies against the wall has to follow those.
    /// </summary>
    Vector3 OnDrawnWall(float u, float height)
    {
        var bank = BankAt(u);
        float rim = RimHeight(bank.X, bank.Z) + 0.25f;
        float column = Math.Clamp(u, 0, 1) * Columns;
        float row = Math.Clamp((rim - height) / (rim - Bottom), 0, 1) * Rows;
        float left = MathF.Min(MathF.Floor(column), Columns - 1);
        float above = MathF.Min(MathF.Floor(row), Rows - 1);

        Vector3 Corner(float x, float y) => WallAt(x / Columns, y / Rows);
        var upper = Vector3.Lerp(Corner(left, above), Corner(left + 1, above), column - left);
        var lower = Vector3.Lerp(Corner(left, above + 1), Corner(left + 1, above + 1), column - left);
        return Vector3.Lerp(upper, lower, row - above);
    }

    /// <summary>How far the nearest ledge sticks out here: nearly flat on top, and a long slope below.</summary>
    float LedgesAt(float u, float height)
    {
        float most = 0;
        foreach (var ledge in _ledges)
        {
            float aside = (u - ledge.U) * ledge.MetersPerU / HalfLedge;
            float below = ledge.Height - height;
            if (MathF.Abs(aside) > 1 || below is < -0.1f or > 1.1f) continue;
            float slope = below < 0.02f ? SmoothStep(-0.1f, 0.02f, below) : MathF.Pow(1 - below / 1.1f, 1.5f);
            most = MathF.Max(most, LedgeDepth * slope * SmoothStep(1, 0.45f, MathF.Abs(aside)));
        }
        return most;
    }

    static Vector3 ClayColor(float u, Vector3 place)
    {
        float wobble = 0.5f * Noise(u * 16, 2) + 0.25f * Noise(u * 50, place.Y);
        float down = Math.Clamp((6.4f - place.Y - wobble) / 7.2f, 0, 0.999f) * (Layers.Length - 1);
        int layer = (int)down;
        var clay = Mix(Layers[layer], Layers[layer + 1], SmoothStep(0.35f, 0.75f, down - layer));
        float streak = Noise(u * 75, place.Y * 0.35f);
        float wet = SmoothStep(River.Level + 1.0f, River.Level + 0.2f, place.Y);
        return clay * (0.80f + 0.36f * streak) * (1 - 0.45f * wet);
    }

    // ---- Seats --------------------------------------------------------------------------------------------

    /// <summary>
    /// Generations of claws and bills have worn steps into the wall. A macaw clings there with its tail out. The places
    /// are chosen first, and only then the wall is made, with a bump for each of them.
    /// </summary>
    void ChooseLedges(List<Perch> perches)
    {
        const int most = 48;
        var chosen = new List<Ledge>();
        for (int tries = 0; tries < 3000 && chosen.Count < most; tries++)
        {
            float u = _stage.Between(0.12f, 0.72f);
            float height = _stage.Between(0.7f, 5.0f);
            var bank = BankAt(u);
            float rim = RimHeight(bank.X, bank.Z) + 0.25f;
            if (height > rim - 1.1f) continue;

            float metersPerU = MetersPerU(u);
            // A sitting macaw is far taller than it is wide.
            bool isTooClose = chosen.Any(other =>
                new Vector2((other.U - u) * metersPerU, (other.Height - height) / 1.25f).Length() < 1);
            if (isTooClose) continue;

            chosen.Add(new Ledge(u, height, metersPerU));
            var outward = OutwardAt(u);
            var wall = WallAt(u, (rim - height) / (rim - Bottom));
            perches.Add(new Perch(wall + outward * LedgeDepth * 0.6f + new Vector3(0, 0.03f, 0), outward,
                Facing: -outward));
        }
        _ledges.AddRange(chosen);
    }

    // ---- The forest looks over the edge -------------------------------------------------------------------

    void HangGreeneryOverTheRim()
    {
        for (int i = 0; i < 46; i++)
        {
            float u = (i + _stage.Between(0, 1)) / 46;
            var rim = WallAt(u, 0.04f);
            var tone = JungleTree.Greens[_stage.Rng.Next(JungleTree.Greens.Length)];
            var radii = new Vector3(1, 0.6f, 0.8f) * _stage.Between(0.6f, 1.15f);
            JungleTree.AddHeap(_stage, rim + new Vector3(0, 0.35f, 0), radii, tone, leaves: 34, leafSize: 0.42f);

            if (i % 2 == 0)
                HangVine(u, length: _stage.Between(0.8f, 2.8f));
        }
        for (int i = 0; i < 26; i++)        // roots that suddenly found themselves in the open air
        {
            float u = _stage.Between(0.05f, 0.95f);
            float wander = _stage.Between(0.3f, 0.7f);
            LayRoot(u, wander, length: _stage.Between(0.8f, 2.4f));
        }
    }

    void HangVine(float u, float length)
    {
        const float room = 0.12f;           // meters between the vine and the wall, for its leaves
        u = BesideTheSeats(u, length);
        var outward = OutwardAt(u);
        var from = WallAt(u, 0.04f) + outward * 0.5f;
        HangingVine.Add(_stage, from, length, leafSize: 0.22f, keepClear: place =>
        {
            float inside = Vector3.Dot(OnDrawnWall(u, place.Y) - place, outward) + room;
            return place + outward * MathF.Max(inside, 0);
        });
    }

    /// <summary>
    /// It feels its way down over every bump of the wall, gets thinner, and disappears into the clay in the end.
    /// </summary>
    /// <param name="wander">How far it strays to one side on its way, in meters.</param>
    void LayRoot(float u, float wander, float length)
    {
        const int pieces = 8;
        const float thick = 0.045f;
        const float thin = 0.012f;
        u = BesideTheSeats(u, length);
        float top = WallAt(u, 0.04f).Y;
        float metersPerU = MetersPerU(u);
        var bark = Hex(0x5E4632) * (0.8f + 0.5f * Noise(u * 90, 4));

        Vector3 At(float share)
        {
            float aside = wander * (Noise(share * 3 + u * 200, 5) - 0.5f) * MathF.Min(share * 3, 1);
            float place = u + aside / metersPerU;
            // Half sunk into the wall, and at the tip completely.
            float proud = share < 1 ? 0.5f * float.Lerp(thick, thin, share) : -thick;
            return OnDrawnWall(place, top - length * share) + OutwardAt(place) * proud;
        }

        for (int i = 0; i < pieces; i++)
        {
            float share = i / (float)pieces;
            float next = (i + 1f) / pieces;
            _stage.Solid.Tube(At(share), At(next), float.Lerp(thick, thin, share), float.Lerp(thick, thin, next), 3,
                bark, caps: false);
        }
    }

    /// <summary>
    /// The macaws tear off whatever hangs in front of their seats, so greenery only lasts in between. Looks for the
    /// nearest such place to either side.
    /// </summary>
    float BesideTheSeats(float u, float length)
    {
        const float halfSeat = 0.38f;       // meters
        const float macaw = 0.8f;           // height of a sitting one in meters
        const float step = 0.1f;
        float lowest = WallAt(u, 0.04f).Y - length;
        float metersPerU = MetersPerU(u);

        bool IsFree(float place) => !_ledges.Any(ledge =>
            ledge.Height + macaw > lowest && MathF.Abs(ledge.U - place) * metersPerU < halfSeat);

        for (float aside = 0; aside < 2; aside += step)
        {
            if (IsFree(u + aside / metersPerU)) return u + aside / metersPerU;
            if (IsFree(u - aside / metersPerU)) return u - aside / metersPerU;
        }
        return u;
    }
}
