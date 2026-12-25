using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.London;

/// <summary>
/// One pole for the whole street, and from its top a wire to every house, like the ribbons of a maypole. Nobody ever
/// thought of it as furniture for birds.
/// </summary>
sealed class TelephonePole
{
    const float Height = 8.6f;              // meters

    static readonly Vector3 Iron = Hex(0x4A4E52);
    static readonly Vector3 Porcelain = Hex(0xF2EFE6);

    readonly Stage _stage;
    readonly Vector3 _top;

    public TelephonePole(Stage stage, Vector3 foot)
    {
        _stage = stage;
        _top = foot + new Vector3(0, Height, 0);
        var mesh = stage.Solid;
        mesh.Tube(foot - new Vector3(0, 0.4f, 0), _top + new Vector3(0, 0.25f, 0), 0.15f, 0.10f, 8, Hex(0x6A5644));
        for (int step = 0; step < 9; step++)
        {
            float side = step % 2 * 2 - 1;
            var rung = foot + new Vector3(side * 0.10f, 3.4f + step * 0.5f, 0.06f);
            mesh.Tube(rung, rung + new Vector3(side * 0.20f, 0, 0), 0.018f, 0.018f, 4, Iron);
        }
        mesh.Tube(_top - new Vector3(0, 0.22f, 0), _top - new Vector3(0, 0.12f, 0), 0.24f, 0.24f, 10, Iron);
    }

    /// <param name="onWall">Where the bracket is screwed to the house.</param>
    /// <param name="yaw">In degrees: the way the wall faces.</param>
    /// <param name="perches">Receives places along the wire, if birds may sit there.</param>
    public void ConnectHouse(Vector3 onWall, float yaw, List<Perch>? perches)
    {
        var tied = AddInsulator(onWall, yaw);
        AddWire(_top - new Vector3(0, 0.17f, 0), tied, perches);
    }

    /// <summary>A bracket, and on it a small bell of white porcelain that holds the wire.</summary>
    /// <returns>Where the wire is tied.</returns>
    Vector3 AddInsulator(Vector3 onWall, float yaw)
    {
        const float fromWall = 0.20f;
        var mesh = _stage.Solid;
        var tied = Vector3.Zero;
        mesh.At(onWall, yaw, scale: 1, () =>
        {
            mesh.Box(new(0, 0, 0.02f), new(0.12f, 0.22f, 0.04f), Iron);
            mesh.Tube(new(0, -0.05f, 0), new(0, -0.05f, fromWall), 0.02f, 0.02f, 5, Iron);
            mesh.Tube(new(0, -0.06f, fromWall), new(0, 0.03f, fromWall), 0.065f, 0.045f, 8, Porcelain);
            mesh.Tube(new(0, 0.03f, fromWall), new(0, 0.11f, fromWall), 0.055f, 0.025f, 8, Porcelain);
            tied = mesh.ToWorld(new(0, 0.03f, fromWall));
        });
        return tied;
    }

    void AddWire(Vector3 from, Vector3 to, List<Perch>? perches)
    {
        const float sag = 0.45f;
        const int pieces = 9;
        Vector3 OnWire(float t) => Vector3.Lerp(from, to, t) - new Vector3(0, sag * 4 * t * (1 - t), 0);
        for (int i = 0; i < pieces; i++)
            _stage.Solid.Tube(OnWire(i / (float)pieces), OnWire((i + 1f) / pieces), 0.017f, 0.017f, 3, Hex(0x2B2C2E),
                caps: false);
        if (perches == null) return;

        float length = Vector3.Distance(from, to);
        var along = Vector3.Normalize((to - from) with { Y = 0 });
        var across = new Vector3(-along.Z, 0, along.X);
        for (float distance = 1.0f; distance < length - 1.6f; distance += 0.85f)
        {
            // With the tail to one side of the wire and the head to the other, as they like.
            var facing = _stage.Rng.Next(3) == 0 ? -across : across;
            perches.Add(new Perch(OnWire(distance / length) + new Vector3(0, 0.02f, 0), Vector3.UnitY, facing));
        }
    }
}
