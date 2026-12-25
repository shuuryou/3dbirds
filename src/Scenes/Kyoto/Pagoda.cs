using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Kyoto;

/// <summary>
/// Five roofs above each other, every one a little smaller, and a bronze spire of nine rings. The post in the middle
/// carries nothing: it hangs free, and in an earthquake it swings against the stories. None has ever fallen over.
/// </summary>
static class Pagoda
{
    const int Stories = 5;
    const float StoryHeight = 3.3f;        // meters, from one roof to the next

    static readonly Vector3 Timber = Hex(0x8E4A36);
    static readonly Vector3 Plaster = Hex(0xE4DCCC);
    static readonly Vector3 Bronze = Hex(0x4E6258);

    public static void Add(Stage stage, Vector3 at, float yaw, float scale)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale, () =>
        {
            mesh.Box(new(0, 0, 0), new(9.5f, 2, 9.5f), Hex(0x9C988C));
            for (int story = 0; story < Stories; story++)
            {
                float shrink = 1 - 0.085f * story;
                float foot = 1 + story * StoryHeight * (1 - 0.02f * story);
                AddStory(mesh, foot, 2.9f * shrink, isTop: story == Stories - 1);
            }
            AddSpire(mesh, foot: 1 + Stories * StoryHeight * 0.93f + 1.6f);
        });
    }

    static void AddStory(MeshBuilder mesh, float foot, float halfWall, bool isTop)
    {
        const float wall = 2.2f;
        mesh.Box(new(0, foot + wall / 2, 0), new(halfWall * 1.94f, wall, halfWall * 1.94f), Plaster);
        mesh.Box(new(0, foot + 0.35f, 0), new(halfWall * 2.5f, 0.14f, halfWall * 2.5f), Timber);     // the balcony
        mesh.Box(new(0, foot + 0.80f, 0), new(halfWall * 2.5f, 0.10f, halfWall * 2.5f), Timber);
        for (int side = 0; side < 4; side++)
        {
            mesh.At(Matrix4x4.CreateRotationY(side * MathF.Tau / 4), () =>
            {
                for (int post = 0; post < 4; post++)
                {
                    float x = halfWall * (post * 2 / 3f - 1);
                    mesh.Box(new(x, foot + wall / 2, halfWall), new(0.26f, wall, 0.26f), Timber);
                }
                mesh.Box(new(0, foot + wall * 0.5f, halfWall), new(halfWall * 0.5f, wall, 0.10f), Timber * 0.6f);
                mesh.Box(new(0, foot + wall, halfWall + 0.1f), new(halfWall * 2.2f, 0.36f, 0.4f), Timber);
            });
        }
        var roof = new CurvedRoof(halfWall + 2.1f, isTop ? 0.1f : halfWall * 0.86f, isTop ? 2.0f : 1.15f, 0.6f,
            halfWall, TileGap: 0.7f) { Wood = Timber, IsFar = true };
        mesh.At(Matrix4x4.CreateTranslation(0, foot + wall + 0.15f, 0), () => roof.Add(mesh));
    }

    static void AddSpire(MeshBuilder mesh, float foot)
    {
        const float height = 6.6f;
        mesh.Tube(new(0, foot - 0.8f, 0), new(0, foot + height, 0), 0.10f, 0.05f, 6, Bronze);
        mesh.Ball(new(0, foot, 0), new(0.55f, 0.4f, 0.55f), detail: 1, Bronze);
        for (int ring = 0; ring < 9; ring++)
        {
            float y = foot + 0.9f + ring * 0.42f;
            float radius = 0.52f - 0.025f * ring;
            mesh.Tube(new(0, y, 0), new(0, y + 0.13f, 0), radius, radius, 10, Bronze);
        }
        mesh.Ball(new(0, foot + height, 0), new(0.16f, 0.22f, 0.16f), detail: 1, Hex(0xC9A24A));
    }
}
