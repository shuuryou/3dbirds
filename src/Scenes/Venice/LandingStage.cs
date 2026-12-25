using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Venice;

/// <summary>
/// Right: a wooden jetty, and the gondolas at their poles with the bows toward us, at a slant so that one can see how
/// long they are.
/// </summary>
static class LandingStage
{
    const int Berths = 3;
    const float BerthWidth = 2.45f;         // meters
    const float Slant = -40;                // degrees; the bows point to the left

    const float Clearance = 0.35f;          // meters between a stern and the jetty

    static readonly Vector3 Planks = Hex(0xA58A6C);
    static readonly Vector3 Red = Hex(0xC23A34);
    static readonly Vector3 Blue = Hex(0x2C5FA3);
    static readonly Vector3 Cream = Hex(0xF4EEDF);

    /// <summary>The jetty itself, as (x, z): two opposite corners.</summary>
    public static readonly (Vector2 From, Vector2 To) Deck = (new(6.2f, -4.2f), new(17, -1.6f));

    public static void Add(Stage stage, float waterLevel)
    {
        LayDeck(stage, waterLevel);
        MoorGondolas(stage, waterLevel);
        PutUpSign(stage);
    }

    static void LayDeck(Stage stage, float waterLevel)
    {
        const float plank = 0.36f;
        float middle = (Deck.From.Y + Deck.To.Y) / 2;
        float depth = Deck.To.Y - Deck.From.Y;
        for (float x = Deck.From.X; x < Deck.To.X; x += plank)
            stage.Solid.Box(new(x + plank / 2, -0.06f, middle), new(plank - 0.03f, 0.12f, depth),
                Planks.Jitter(stage.Rng, 0.14f));
        foreach (float z in new[] { Deck.From.Y + 0.15f, Deck.To.Y - 0.15f })
        {
            stage.Solid.Box(new((Deck.From.X + Deck.To.X) / 2, -0.22f, z), new(Deck.To.X - Deck.From.X, 0.2f, 0.14f),
                Planks * 0.6f);
            for (float x = Deck.From.X + 0.3f; x < Deck.To.X; x += 2.6f)
                stage.Solid.Tube(new(x, waterLevel - 1, z), new(x, -0.1f, z), 0.13f, 0.13f, 7, Planks * 0.55f);
        }
    }

    static void MoorGondolas(Stage stage, float waterLevel)
    {
        var slip = Matrix4x4.CreateRotationY(Slant * MathF.PI / 180)
            * Matrix4x4.CreateTranslation(11.6f, waterLevel, 2.6f);
        Vector3 InSlip(float across, float along) => Vector3.Transform(new Vector3(across, 0, along), slip);

        for (int berth = 0; berth < Berths; berth++)
        {
            float across = (berth - (Berths - 1) / 2f) * BerthWidth;
            float along = stage.Between(-0.35f, 0.25f);
            // They lie at a slant to the jetty, so the one on the left has to lie further out to stay clear of it.
            float stern = InSlip(across, along - Gondola.HalfLength).Z;
            float overlap = MathF.Max(Deck.To.Y + Clearance - stern, 0);
            along += overlap / MathF.Cos(Slant * MathF.PI / 180);
            var place = Matrix4x4.CreateTranslation(InSlip(across, along));
            place = Matrix4x4.CreateRotationY(Slant * MathF.PI / 180 + stage.Between(-0.03f, 0.03f)) * place;
            Moor(stage, place, character: berth * 2.4f, isCovered: berth == 1);
        }
        for (int row = 0; row <= Berths; row++)
        {
            float across = (row - Berths / 2f) * BerthWidth;
            var color = row % 2 == 0 ? Red : Blue;
            foreach (float along in new[] { -2.4f, 3.5f })
            {
                var lean = new Vector2(stage.Between(-0.12f, 0.12f), stage.Between(-0.08f, 0.08f));
                MooringPole.Add(stage, InSlip(across + stage.Between(-0.12f, 0.12f), along), stage.Between(2.5f, 3.2f),
                    color, Cream, lean, stage.SideB);
            }
        }
    }

    static void Moor(Stage stage, Matrix4x4 place, float character, bool isCovered)
    {
        Matrix4x4 Pose(float time) => Gondola.Nod(place, time, character);
        stage.Props.Add(new Prop(Gondola.BuildHull(), Pose, SurfaceKind.Glossy));
        stage.Props.Add(new Prop(isCovered ? Gondola.BuildCover() : Gondola.BuildFittings(), Pose));
    }

    /// <summary>A mast with a long pennant, which knows where the wind comes from.</summary>
    static void PutUpSign(Stage stage)
    {
        const int cells = 16;
        const float length = 2.6f;
        var foot = new Vector3(Deck.To.X - 0.6f, 0, Deck.From.Y + 0.5f);
        stage.Solid.Tube(foot, foot + new Vector3(0, 6.6f, 0), 0.07f, 0.045f, 8, Cream);
        stage.Solid.Ball(foot + new Vector3(0, 6.68f, 0), new(0.11f, 0.11f, 0.11f), detail: 1, Hex(0xD9A63A));
        stage.SideB.Add(new Perch(foot + new Vector3(0, 6.78f, 0), Vector3.UnitY) { IsPrized = true });
        for (int i = 0; i < cells; i++)
        {
            Vector3 Edge(float share, int side)
            {
                float half = 0.34f * (1 - 0.75f * share);
                var wave = new Vector3(0, 0.10f * MathF.Sin(share * 9), 0.30f * MathF.Sin(share * 7)) * share;
                return foot + new Vector3(-share * length, 6.1f + side * half - 0.25f * share, 0) + wave;
            }

            float from = i / (float)cells;
            float to = (i + 1f) / cells;
            var color = i / 2 % 2 == 0 ? Red : Hex(0xE4B23C);
            void AddCorner(float share, int side) =>
                stage.Solid.Raw(Edge(share, side), Vector3.Zero, color, new Vector2(3.5f * share, 0));
            AddCorner(from, -1);
            AddCorner(to, -1);
            AddCorner(to, 1);
            AddCorner(from, -1);
            AddCorner(to, 1);
            AddCorner(from, 1);
        }
    }
}
