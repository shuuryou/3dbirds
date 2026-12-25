using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// One flamingo of the thousands on the far side of a lake. At this distance it is a paper cut-out of about twenty
/// triangles that always shows us its side. The outline is all we see of it, so that has to be right.
/// </summary>
public static class DistantFlamingo
{
    /// <param name="foot">Where it stands. Slightly below the water is best.</param>
    /// <param name="facing">1 looks to the right, -1 to the left.</param>
    public static void Add(Stage stage, Vector3 foot, int facing)
    {
        var mesh = stage.Solid;
        var pink = Hex(0xEE8088).Jitter(stage.Rng, 0.15f);
        float size = stage.Between(0.8f, 1.05f);
        Vector3 At(Vector2 place) => foot + new Vector3(place.X * facing, place.Y, 0) * size;

        foreach (float leg in new[] { -0.05f, 0.07f })
            mesh.Tri(At(new(leg - 0.02f, 0)), At(new(leg + 0.02f, 0)), At(new(leg, 1.05f)), pink * 0.7f);

        // The outline of the body, all around from the tail over the back to the breast and the belly.
        ReadOnlySpan<Vector2> body =
        [
            new(-0.42f, 1.02f), new(-0.18f, 1.27f), new(0.10f, 1.32f), new(0.27f, 1.20f), new(0.17f, 1.01f),
            new(-0.10f, 0.95f),
        ];
        for (int i = 2; i < body.Length; i++)
            mesh.Tri(At(body[0]), At(body[i - 1]), At(body[i]), pink);

        // The neck is an S when the bird looks around, and a hook when it feeds.
        bool isFeeding = stage.Rng.NextSingle() < 0.55f;
        ReadOnlySpan<Vector2> neck = isFeeding
            ? [new(0.18f, 1.20f), new(0.40f, 1.24f), new(0.52f, 0.92f), new(0.47f, 0.50f), new(0.46f, 0.20f)]
            : [new(0.18f, 1.18f), new(0.40f, 1.22f), new(0.40f, 1.45f), new(0.28f, 1.70f), new(0.34f, 1.93f)];
        for (int i = 1; i < neck.Length; i++)
        {
            var step = Vector2.Normalize(neck[i] - neck[i - 1]);
            var half = new Vector2(-step.Y, step.X) * 0.04f;
            mesh.Quad(At(neck[i - 1] - half), At(neck[i - 1] + half), At(neck[i] + half), At(neck[i] - half), pink);
        }

        // A small round head, and the bill that is bent downward. When it feeds, everything is upside down.
        var head = neck[^1];
        float down = isFeeding ? 1 : -1;
        mesh.Quad(At(head + new Vector2(-0.06f, 0)), At(head + new Vector2(0.02f, 0.07f)),
            At(head + new Vector2(0.10f, 0)), At(head + new Vector2(0.02f, -0.07f)), pink);
        mesh.Tri(At(head + new Vector2(0.06f, 0.05f)), At(head + new Vector2(0.06f, -0.05f)),
            At(head + new Vector2(0.17f, 0.15f * down)), Hex(0x4A2C30));
    }
}
