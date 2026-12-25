using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Frankfurt;

/// <summary>What a city leaves on the ground by the evening, which is why there are pigeons.</summary>
static class Litter
{
    public static void Add(Stage stage)
    {
        ScatterCrumbs(stage);
        AddPretzel(stage, new(-6.4f, 0.05f, 8.2f), yaw: 25);
        DropScooter(stage, new(0.5f, 0, 7.4f), yaw: 28);
    }

    /// <summary>What a city drops in a day. Most of it was a pretzel.</summary>
    static void ScatterCrumbs(Stage stage)
    {
        for (int i = 0; i < 240; i++)
        {
            int side = i % 2 * 2 - 1;
            var spot = new Vector3(side * stage.Between(2, 13), 0.012f, stage.Between(5, 14.5f));
            float size = stage.Between(0.018f, 0.038f);
            stage.Solid.Tri(spot + new Vector3(-size, 0, 0), spot + new Vector3(size, 0, 0),
                spot + new Vector3(0, size, -size), Hex(0xD8B47A));
        }
    }

    /// <summary>One bent roll of dough, thick in the belly and thin at the ends, with salt.</summary>
    static void AddPretzel(Stage stage, Vector3 at, float yaw)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 0.62f, () =>
        {
            Vector3[] roll =
            [
                new(-0.22f, 0.06f, 0.42f), new(-0.02f, 0.10f, 0.12f), new(0.16f, 0.05f, -0.12f), new(0.48f, 0, -0.36f),
                new(0.66f, 0, 0.02f), new(0.42f, 0, 0.44f), new(0, 0, 0.52f), new(-0.42f, 0, 0.44f),
                new(-0.66f, 0, 0.02f), new(-0.48f, 0, -0.36f), new(-0.16f, 0.05f, -0.12f), new(0.02f, 0.13f, 0.12f),
                new(0.22f, 0.06f, 0.42f),
            ];
            float[] thickness = [0.04f, 0.06f, 0.09f, 0.13f, 0.09f, 0.06f, 0.04f];
            mesh.Hose(roll, thickness, sides: 10, Hex(0x9A5A2A), helper: Vector3.UnitY);
            for (int i = 0; i < 26; i++)
            {
                // The grains lie on the dough: a little to the side of the top, and as high as it is thick there.
                float lean = stage.Between(-1, 1);
                float place = stage.Between(3, 9);
                float radius = Sample(thickness, place / (roll.Length - 1));
                var along = PointOnCurve(roll, place + 0.1f) - PointOnCurve(roll, place - 0.1f);
                var across = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY));
                var onTop = (across * MathF.Sin(lean) + Vector3.UnitY * MathF.Cos(lean)) * radius;
                mesh.Box(PointOnCurve(roll, place) + onTop, new Vector3(0.03f), Hex(0xF4F0E6));
            }
        });
    }

    /// <summary>
    /// A hired electric scooter in its natural position. Built standing up, then tipped over: a quarter turn about
    /// the Z axis, and lifted by half the width of the deck.
    /// </summary>
    static void DropScooter(Stage stage, Vector3 at, float yaw)
    {
        var mesh = stage.Solid;
        var lime = Hex(0x9CC83C);
        var black = Hex(0x24262A);
        var place = Matrix4x4.CreateRotationZ(-MathF.PI / 2 + 0.12f)
            * Matrix4x4.CreateRotationY(yaw * MathF.PI / 180)
            * Matrix4x4.CreateTranslation(at + new Vector3(0, 0.13f, 0));
        mesh.At(place, () =>
        {
            mesh.Box(new(0, 0.16f, 0), new(0.22f, 0.07f, 0.95f), black);
            mesh.Box(new(0, 0.20f, 0), new(0.17f, 0.02f, 0.80f), lime);
            mesh.Tube(new(0, 0.17f, 0.45f), new(0, 0.30f, 0.66f), 0.045f, 0.045f, 6, lime);
            mesh.Tube(new(0, 0.24f, 0.68f), new(0, 1.28f, 0.52f), 0.04f, 0.035f, 7, lime);
            mesh.Tube(new(-0.30f, 1.28f, 0.52f), new(0.30f, 1.28f, 0.52f), 0.025f, 0.025f, 6, black);
            foreach (float z in new[] { -0.60f, 0.72f })
                mesh.Tube(new(-0.035f, 0.13f, z), new(0.035f, 0.13f, z), 0.13f, 0.13f, 12, black);
            // Still blinking.
            mesh.Glow = 2;
            mesh.Box(new(0, 1.14f, 0.59f), new(0.06f, 0.05f, 0.04f), Hex(0xE8F4FF));
            mesh.Glow = 0;
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0.4f, 0.1f, 0.3f), new(1.1f, 0.4f, 1.1f)));
    }
}
