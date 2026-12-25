using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A gondola, with its bow toward +Z and the surface of the water at Y = 0. A boat builder draws a few curves along
/// the boat (how wide, how deep, how high the rim) and everything else follows from them. So does this class: planks,
/// decks and cushions only ask the curves where they are.
/// <para>
/// It comes in two parts, because black lacquer shines and velvet does not. Draw the hull with
/// <see cref="SurfaceKind.Glossy"/>.
/// </para>
/// </summary>
public static class Gondola
{
    public const float HalfLength = 4.1f;   // meters
    public const float FloorHeight = 0.10f;

    /// <summary>Where the gondolier stands: on the stern deck, as a share of the length (-1 is the very end).</summary>
    public const float SternDeck = -0.66f;
    const float BowDeck = 0.50f;
    const float Beam = 0.72f;               // half the width in the middle
    const int Sections = 28;

    static readonly Vector3 Lacquer = Hex(0x17171B);
    static readonly Vector3 Deck = Hex(0x232228);
    static readonly Vector3 Velvet = Hex(0xB3202C);
    static readonly Vector3 Brass = Hex(0xD6A640);
    static readonly Vector3 Steel = Hex(0x5F6B78);
    static readonly Vector3 Walnut = Hex(0x7A4A2C);

    // ---- The lines of the boat. Along runs from -1 (stern) to 1 (bow). ------------------------------------

    /// <summary>The top of the steel comb on the bow: a seat for one.</summary>
    public static readonly Vector3 FerroTop = new(0, Keel(1) - 0.05f + 1.49f, HalfLength + 0.15f);

    static float HalfWidth(float along) =>
        Beam * MathF.Max(1 - MathF.Pow(MathF.Abs(along), 2.1f), 0) + 0.02f;

    /// <summary>Height of the rim: low in the middle, and up like a banana at both ends.</summary>
    public static float Rim(float along)
    {
        float rise = along < 0 ? 0.62f : 0.46f;
        return 0.40f + rise * MathF.Pow(MathF.Abs(along), 3.4f);
    }

    static float Keel(float along) => -0.24f + 0.74f * MathF.Pow(MathF.Abs(along), 3.0f);

    /// <summary>
    /// Half the width further down: a quarter of a wave, which leaves the rim steeply and closes at the keel.
    /// </summary>
    static float HalfWidthAt(float along, float height)
    {
        float down = (Rim(along) - height) / (Rim(along) - Keel(along));
        return HalfWidth(along) * MathF.Cos(Math.Clamp(down, 0, 1) * MathF.PI / 2);
    }

    /// <param name="side">-1 to 1, from rim to rim.</param>
    public static Vector3 OnRim(float along, float side) => new(side * HalfWidth(along), Rim(along),
        along * HalfLength);

    /// <summary>The same for a deck, which arches a little so that the water runs off.</summary>
    public static Vector3 OnDeck(float along, float side) =>
        OnRim(along, side * 0.97f) + new Vector3(0, 0.07f * (1 - side * side) * HalfWidth(along) / Beam, 0);

    // ---- Hull ---------------------------------------------------------------------------------------------

    public static MeshBuilder BuildHull()
    {
        var mesh = new MeshBuilder();
        foreach (int side in new[] { -1, 1 })
            AddPlanking(mesh, side);
        AddFerro(mesh);
        return mesh;
    }

    /// <summary>The decks, and a dull lining on the inside of the planks.</summary>
    static void AddDecks(MeshBuilder mesh)
    {
        foreach (int side in new[] { -1, 1 })
        {
            mesh.AddSurface(columns: 14, rows: 1,
                (u, v) =>
                {
                    float along = float.Lerp(SternDeck, BowDeck + 0.1f, side > 0 ? u : 1 - u);
                    float width = 0.95f * HalfWidthAt(along, float.Lerp(Rim(along), FloorHeight, v));
                    return new Vector3(side * width, float.Lerp(Rim(along) + 0.01f, FloorHeight, v),
                        along * HalfLength);
                },
                (_, _, _) => Deck);
        }
        AddDeck(mesh, from: -1, to: SternDeck + 0.26f);
        AddDeck(mesh, from: BowDeck, to: 1);
    }

    /// <summary>One side of the hull, from the rim down to the keel, bulging outward on the way.</summary>
    static void AddPlanking(MeshBuilder mesh, int side)
    {
        mesh.AddSurface(Sections, rows: 4,
            (u, v) =>
            {
                float along = (2 * u - 1) * side;           // the other way around on the other side, see AddSurface
                float down = v * v * 0.35f + v * 0.65f;
                float height = float.Lerp(Rim(along), Keel(along), down);
                return new Vector3(-side * HalfWidthAt(along, height), height, along * HalfLength);
            },
            (_, _, _) => Lacquer);
        for (int i = 0; i < Sections; i++)
        {
            float along = i * 2f / Sections - 1;
            mesh.Tube(OnRim(along, side), OnRim(along + 2f / Sections, side), 0.028f, 0.028f, 4, Lacquer, caps: false);
        }
    }

    static void AddDeck(MeshBuilder mesh, float from, float to)
    {
        mesh.AddSurface(columns: 6, rows: 10,
            (u, v) => OnDeck(float.Lerp(to, from, v), 1 - 2 * u),
            (_, _, _) => Deck);
    }

    /// <summary>
    /// The steel comb on the bow. Six teeth for the six districts of Venice, one that looks backward for the island of
    /// Giudecca, and the hat of the Doge on top.
    /// </summary>
    static void AddFerro(MeshBuilder mesh)
    {
        const float thickness = 0.035f;
        float z = HalfLength;
        var foot = new Vector3(0, Keel(1) - 0.05f, z - 0.02f);
        void Plate(Vector3 center, Vector3 size) => mesh.Box(center, size with { X = thickness }, Steel);

        Plate(foot + new Vector3(0, 0.50f, 0.03f), new(0, 1.05f, 0.11f));
        for (int tooth = 0; tooth < 6; tooth++)
            Plate(foot + new Vector3(0, 0.16f + tooth * 0.125f, 0.19f), new(0, 0.075f, 0.24f));
        Plate(foot + new Vector3(0, 0.92f, -0.13f), new(0, 0.075f, 0.24f));

        // The hat: a broad blade that leans forward, thin on edge and wide from the side.
        var side = new Vector3(thickness / 2, 0, 0);
        Vector3[] hat =
        [
            new(0, 1.00f, -0.04f), new(0, 1.18f, -0.10f), new(0, 1.40f, -0.02f), new(0, 1.50f, 0.17f),
            new(0, 1.36f, 0.34f), new(0, 1.13f, 0.33f), new(0, 1.00f, 0.13f),
        ];
        for (int i = 0; i < hat.Length; i++)
        {
            var here = foot + hat[i];
            var next = foot + hat[(i + 1) % hat.Length];
            var middle = foot + new Vector3(0, 1.24f, 0.12f);
            mesh.Tri(middle + side, here + side, next + side, Steel);
            mesh.Tri(middle - side, here - side, next - side, Steel);
            mesh.Quad(here - side, here + side, next + side, next - side, Steel);
        }
        // The curl at the stern is much smaller.
        mesh.Box(new(0, Rim(-1) + 0.10f, -HalfLength), new(thickness, 0.42f, 0.10f), Steel);
    }

    // ---- What is in it ------------------------------------------------------------------------------------

    /// <param name="hasSeat">False if somebody else brings the seat.</param>
    public static MeshBuilder BuildFittings(bool hasSeat = true)
    {
        var mesh = new MeshBuilder();
        AddDecks(mesh);
        AddFloor(mesh);
        AddOarlock(mesh);
        foreach (int side in new[] { -1, 1 })
        {
            // Little chairs along the sides, and a brass sea horse on either rim. From here it is a brass something.
            mesh.Box(new(side * 0.40f, FloorHeight + 0.20f, 0.95f), new(0.30f, 0.34f, 0.42f), Velvet);
            var horse = OnRim(0.10f, side);
            mesh.Tube(horse, horse + new Vector3(0, 0.17f, 0), 0.035f, 0.05f, 6, Brass);
            mesh.Ball(horse + new Vector3(0, 0.22f, 0.02f), new(0.045f, 0.05f, 0.075f), detail: 1, Brass);
        }
        if (hasSeat) mesh.At(Matrix4x4.CreateTranslation(SeatPlace), () => AddSeat(mesh));
        return mesh;
    }

    /// <summary>Where the love seat stands: the middle of its foot.</summary>
    public static readonly Vector3 SeatPlace = new(0, FloorHeight, -0.75f);

    /// <summary>
    /// The love seat: a fat red cushion, and a back in the shape of a heart, because subtlety is for other cities. It
    /// looks toward the bow.
    /// </summary>
    public static void AddSeat(MeshBuilder mesh)
    {
        mesh.Ball(new(0, 0.20f, 0.05f), new(0.56f, 0.20f, 0.46f), detail: 2, Velvet);
        Vector2[] heart =
        [
            new(0, 0.12f), new(0.34f, 0.34f), new(0.58f, 0.62f), new(0.60f, 0.86f), new(0.42f, 1.02f),
            new(0.18f, 0.99f), new(0, 0.84f), new(-0.18f, 0.99f), new(-0.42f, 1.02f), new(-0.60f, 0.86f),
            new(-0.58f, 0.62f),
            new(-0.34f, 0.34f),
        ];
        var middle = new Vector3(0, 0.62f, -0.36f);
        for (int i = 0; i < heart.Length; i++)
        {
            Vector3 OnBack(Vector2 point) => new(point.X, point.Y, -0.42f - 0.10f * point.Y);
            var here = OnBack(heart[i]);
            var next = OnBack(heart[(i + 1) % heart.Length]);
            mesh.Tri(middle, here, next, Velvet * 1.08f, Velvet * 0.86f, Velvet * 0.86f);
            mesh.Tri(middle - new Vector3(0, 0, 0.22f), here, next, Velvet * 0.7f);
            mesh.Tube(here, next, 0.035f, 0.035f, 5, Brass, caps: false);
        }
    }

    static float FloorHalfWidth(float along) => 0.95f * HalfWidthAt(along, FloorHeight);

    static void AddFloor(MeshBuilder mesh)
    {
        const float to = BowDeck + 0.04f;
        const float from = SternDeck + 0.22f;
        mesh.AddSurface(columns: 2, rows: 10,
            (u, v) =>
            {
                float along = float.Lerp(to, from, v);
                return new Vector3((1 - 2 * u) * FloorHalfWidth(along), FloorHeight, along * HalfLength);
            },
            (_, _, _) => Velvet * 0.72f);
        // The ends of the decks are closed, or one could look below them.
        foreach (float along in new[] { from, to - 0.03f })
        {
            var top = new Vector3(HalfWidth(along) * 0.95f, Rim(along), along * HalfLength);
            var bottom = new Vector3(FloorHalfWidth(along), FloorHeight, along * HalfLength);
            mesh.Quad(top, bottom, bottom with { X = -bottom.X }, top with { X = -top.X }, Deck);
        }
    }

    /// <summary>
    /// Nobody ever sees this one: a sheet over the open part of the boat, from rim to rim, for
    /// <see cref="Renderer.DrawLid"/>. It keeps the water out while the floor is lower than the lagoon.
    /// </summary>
    public static MeshBuilder BuildLid()
    {
        var mesh = new MeshBuilder();
        mesh.AddSurface(columns: 2, rows: 12,
            (u, v) => OnRim(float.Lerp(BowDeck + 0.04f, SternDeck + 0.22f, v), 1 - 2 * u),
            (_, _, _) => Deck);
        return mesh;
    }

    /// <summary>The place of the oar on the rim, on the right-hand side.</summary>
    public static readonly Vector3 Oarlock = OnRim(-0.60f, -1) + new Vector3(-0.02f, 0.46f, 0);

    /// <summary>A carved elbow of walnut, no two alike, with half a dozen notches for as many ways to row.</summary>
    static void AddOarlock(MeshBuilder mesh)
    {
        var foot = Oarlock - new Vector3(-0.02f, 0.50f, 0);
        mesh.Hose([foot, foot + new Vector3(0, 0.22f, -0.07f), Oarlock - new Vector3(0, 0.05f, 0.02f)],
            [0.06f, 0.05f, 0.045f], sides: 6, Walnut);
        mesh.Tube(Oarlock - new Vector3(0, 0.05f, 0.05f), Oarlock + new Vector3(0, 0.08f, -0.10f), 0.035f, 0.025f, 5,
            Walnut);
    }

    /// <summary>The blue cover that a gondola wears until its owner has had his coffee.</summary>
    public static MeshBuilder BuildCover()
    {
        var mesh = new MeshBuilder();
        AddDecks(mesh);
        var blue = Hex(0x2F62A8);
        mesh.AddSurface(columns: 8, rows: 14,
            (u, v) =>
            {
                float along = float.Lerp(0.56f, -0.44f, v);
                float side = 1 - 2 * u;
                float tent = 0.34f * (1 - MathF.Abs(side)) * SmoothStep(0, 0.12f, v) * SmoothStep(1, 0.88f, v);
                float sag = 0.03f * MathF.Sin(v * 22) * (1 - side * side);
                return OnRim(along, side * 1.06f) + new Vector3(0, tent + sag + 0.03f, 0);
            },
            (u, v, _) => blue * (0.94f + 0.08f * MathF.Sin(v * 22)));
        foreach (int side in new[] { -1, 1 })
        {
            mesh.AddSurface(columns: 14, rows: 1,           // and the flap that hangs down over the rim
                (u, v) =>
                {
                    float place = side > 0 ? float.Lerp(-0.44f, 0.56f, u) : float.Lerp(0.56f, -0.44f, u);
                    return OnRim(place, -side * (1.06f + 0.02f * v)) + new Vector3(0, 0.03f - 0.20f * v, 0);
                },
                (_, _, _) => blue * 0.85f);
        }
        return mesh;
    }

    /// <summary>
    /// How it nods at its mooring: a little up and down, a little from side to side, and the bow a little later than
    /// the stern. Three slow waves whose rhythms do not match, so that one never sees it repeat.
    /// </summary>
    /// <param name="place">Where it lies when the water is still.</param>
    /// <param name="character">Any number; makes one move differently from the next.</param>
    public static Matrix4x4 Nod(Matrix4x4 place, float time, float character)
    {
        float lift = 0.035f * MathF.Sin(time * 1.35f + character);
        float roll = 0.045f * MathF.Sin(time * 1.05f + character * 1.7f);
        float pitch = 0.016f * MathF.Sin(time * 1.35f + character + 1.1f);
        return Matrix4x4.CreateFromYawPitchRoll(0, pitch, roll) * Matrix4x4.CreateTranslation(0, lift, 0) * place;
    }
}
