using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Species;
using Raylib_cs;

namespace Birds3D.Tools;

/// <summary>
/// A contact sheet of the birds up close (--portraits): a row per species, a column per pose. Hold it next to photos
/// of the real bird. The birds are lit, shaded and posed exactly as in the scenes.
/// </summary>
static class Portraits
{
    const float FieldOfView = 16;               // degrees; narrow, like the long lens of a bird photographer
    const float Margin = 1.12f;                 // empty space around the bird

    /// <summary>
    /// One column. Angles in degrees: Turn 0 is in front of the bird and 90 at its side, Height 90 is straight above.
    /// Beat is the angle in the wingbeat, 90 at the top and 270 at the bottom; without it the bird sits.
    /// </summary>
    sealed record Pose(float Turn, float Height, float? Beat = null, float HeadYaw = 0, float Feeding = 0);

    static readonly Pose[] Poses =
    [
        new(Turn: 90, Height: 4),
        new(Turn: 40, Height: 12),
        new(Turn: 0, Height: 4),
        new(Turn: 150, Height: 20, HeadYaw: -70),
        new(Turn: 90, Height: 5, Beat: 90),
        new(Turn: 60, Height: -8, Beat: 270),
        new(Turn: 20, Height: 6, Beat: 20),
        new(Turn: 90, Height: -88, Beat: 0),
        new(Turn: 90, Height: 88, Beat: 0),
    ];

    /// <summary>Only for birds that hold their head upside down in the water: on the way, and there.</summary>
    static readonly Pose[] FeedingPoses =
    [
        new(Turn: 90, Height: 4, Feeding: 0.5f),
        new(Turn: 70, Height: 6, Feeding: 1),
    ];

    static readonly Look Daylight = new() { Clouds = 0, Fog = 0, SunDirection = new(0.45f, 0.75f, 0.6f) };

    public static void Run(string file, Switches switches)
    {
        var (width, height) = switches.Size("--size", 360, 300);     // of one picture
        var species = Select(switches.Text("--species"));
        bool showsFeeding = species.All(bird => bird.Shape.HeadFeeding != null);
        Pose[] poses = showsFeeding ? [.. Poses, .. FeedingPoses] : Poses;

        RaylibWindow.Open(width, height, "portraits", ConfigFlags.HiddenWindow | ConfigFlags.Msaa4xHint);
        var sheet = Raylib.GenImageColor(width * poses.Length, height * species.Length, Color.Black);
        using (var renderer = new Renderer())
        {
            for (int row = 0; row < species.Length; row++)
            {
                for (int column = 0; column < poses.Length; column++)
                {
                    var picture = TakePicture(renderer, species[row], poses[column], width, height);
                    var whole = new Rectangle(0, 0, width, height);
                    var place = new Rectangle(column * width, row * height, width, height);
                    Raylib.ImageDraw(ref sheet, picture, whole, place, Color.White);
                    Raylib.UnloadImage(picture);
                }
            }
        }
        bool isSaved = Raylib.ExportImage(sheet, file);
        Raylib.UnloadImage(sheet);
        if (!isSaved) throw new IOException($"The picture could not be saved as {file}.");
        Raylib.CloseWindow();
    }

    /// <summary>All birds, or those with the given text in their name.</summary>
    static BirdSpecies[] Select(string? name)
    {
        if (name == null) return Birds.All;
        BirdSpecies[] found =
            [.. Birds.All.Where(bird => bird.Name.Contains(name, StringComparison.OrdinalIgnoreCase))];
        return found.Length > 0 ? found : throw new ArgumentException($"There is no bird called '{name}'.");
    }

    static Image TakePicture(Renderer renderer, BirdSpecies species, Pose pose, int width, int height)
    {
        var bird = PoseBird(species, pose);
        var camera = CameraFor(bird, pose, width / (float)height);
        Raylib.BeginDrawing();
        renderer.DrawFrame(Daylight, camera, width, height, time: 0,
            drawWorld: r => DrawBird(r, bird),
            drawTransparent: _ => { });
        Rlgl.DrawRenderBatchActive();
        var picture = Raylib.LoadImageFromScreen();
        Raylib.EndDrawing();
        return picture;
    }

    static Bird PoseBird(BirdSpecies species, Pose pose)
    {
        float flying = pose.Beat == null ? 0 : 1;
        return new Bird
        {
            Species = species,
            Model = BirdModel.For(species),
            Size = species.Scale,
            Character = 0,
            FlapPhase = (pose.Beat ?? 0) * MathF.PI / 180,
            FlapPower = flying,
            WingOpenness = flying,
            FlyingBlend = flying,
            HeadYaw = pose.HeadYaw * MathF.PI / 180,
            Feeding = pose.Feeding,
        };
    }

    static void DrawBird(Renderer renderer, Bird bird)
    {
        renderer.DrawBird(bird.Species, bird.Transform, bird.Pose, bird.WingRig, isHeadDown: bird.IsHeadDown);
        if (bird.FlyingBlend > 0) return;

        // A flat stone exactly under the feet shows whether the bird floats or sinks.
        var top = new Vector3(0, -bird.FootDrop, 0);
        renderer.DrawRod(top - new Vector3(0, 0.05f * bird.Size, 0), top, 0.30f * bird.Size, Paint.Hex(0x8D8A84));
    }

    /// <summary>Stands back just far enough to get the whole bird in the picture.</summary>
    static Camera3D CameraFor(Bird bird, Pose pose, float aspect)
    {
        float turn = pose.Turn * MathF.PI / 180;
        float height = pose.Height * MathF.PI / 180;
        var towardCamera = new Vector3(
            MathF.Sin(turn) * MathF.Cos(height),
            MathF.Sin(height),
            MathF.Cos(turn) * MathF.Cos(height));

        var mesh = BirdModel.For(bird.Species).Mesh;
        var points = bird.FlyingBlend > 0 ? mesh.Normals : mesh.Positions;
        var lowest = points.Aggregate(Vector3.Min);
        var highest = points.Aggregate(Vector3.Max);
        var middle = (lowest + highest) / 2 * bird.Size;
        float radius = Vector3.Distance(lowest, highest) / 2 * bird.Size * Margin;
        float distance = radius / MathF.Tan(FieldOfView * MathF.PI / 360) / MathF.Max(1, aspect);
        // Seen from straight above or below, "up" would point at the camera; then the bird itself points up.
        var up = MathF.Abs(towardCamera.Y) > 0.9f ? Vector3.UnitZ : Vector3.UnitY;
        return new Camera3D(middle + towardCamera * distance, middle, up, FieldOfView, CameraProjection.Perspective);
    }
}
