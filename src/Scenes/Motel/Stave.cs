using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Motel;

/// <summary>
/// The power line: five wires, one above the other, as in many a small American town. That the birds sit on it like
/// notes on a stave is their own idea. The electrician saw it too, on a slow afternoon with some cable to spare, and
/// added a clef, a flat, and a few swings.
/// <para>
/// The body of a bird is the head of the note. Whoever stands on a wire has it in the gap above. For a note on a line
/// the feet have to be half a gap lower, and that is what the swings are for.
/// </para>
/// </summary>
static class Stave
{
    public const float LowestWire = 5.15f;
    public const float WireGap = 0.74f;
    public const int WireCount = 5;

    const float Sag = 0.32f;
    const int PiecesPerWire = 14;
    const float Thickness = 0.022f;
    const float FirstNote = 2.95f;          // meters from the pole; the clef and the flat need the room before it
    const float RoomForNote = 0.45f;        // meters to either side that no other perch may use
    const float SwingForward = 0.24f;      // meters, so that the bird on it sits in front of the wire

    static readonly Vector3 Wood = Hex(0x54413A);
    static readonly Vector3 Cable = Hex(0x1A171A);

    /// <summary>One wire, made of straight pieces.</summary>
    readonly record struct Wire(Vector3 Start, Vector3 End)
    {
        public float Length => Vector3.Distance(Start, End);

        /// <summary>Along the straight pieces, exactly as drawn, so that the feet touch the wire everywhere.</summary>
        public Vector3 PointAt(float distance)
        {
            float place = Math.Clamp(distance / Length, 0, 0.9999f) * PiecesPerWire;
            int piece = (int)place;
            return Vector3.Lerp(EndOfPiece(piece), EndOfPiece(piece + 1), place - piece);
        }

        public Vector3 EndOfPiece(int piece)
        {
            float t = piece / (float)PiecesPerWire;
            return Vector3.Lerp(Start, End, t) - new Vector3(0, Sag * 4 * t * (1 - t), 0);
        }
    }

    /// <param name="perches">Receives the wires. The tune of the stage refers to them by number.</param>
    /// <param name="side">Which side of the stage the perches belong to: 0 or 1.</param>
    public static void Add(Stage stage, Vector3 from, Vector3 to, List<Perch> perches, int side, float gap)
    {
        foreach (var foot in new[] { from, to })
            AddPole(stage.Solid, stage.OnGround(foot.X, foot.Z));
        Wire[] wires = [.. Enumerable.Range(0, WireCount).Select(i => new Wire(HookAt(from, i), HookAt(to, i)))];

        int firstPerch = perches.Count;
        var notes = AddNotes(stage.Solid, wires, perches);
        var seatsForNotes = perches[firstPerch..];
        foreach (var wire in wires)
            AddWire(stage, wire, perches, seatsForNotes, gap);
        stage.Tune = new Tune(side, firstPerch..perches.Count, notes);

        AddClef(stage.Solid, HookAt(from, 1) + new Vector3(1.5f, -0.05f, 0.05f));
        AddFlat(stage.Solid, HookAt(from, 2) + new Vector3(2.22f, -0.12f, 0.05f));
    }

    static Vector3 HookAt(Vector3 foot, int wire) => new(foot.X, LowestWire + wire * WireGap, foot.Z + 0.2f);

    static void AddPole(MeshBuilder mesh, Vector3 foot)
    {
        const float height = LowestWire + WireCount * WireGap + 0.3f;
        mesh.Tube(foot - new Vector3(0, 0.3f, 0), foot + new Vector3(0, height, 0), 0.17f, 0.12f, 8, Wood);
        for (int wire = 0; wire < WireCount; wire++)
        {
            var hook = HookAt(foot, wire);
            mesh.Tube(hook - new Vector3(0, 0.08f, 0), hook + new Vector3(0, 0.08f, 0), 0.07f, 0.07f, 7, Hex(0xA8BDB4));
        }
        // The transformer, gray and round, without which no pole is complete.
        mesh.Tube(foot + new Vector3(0, 3.55f, 0.36f), foot + new Vector3(0, 4.45f, 0.36f), 0.26f, 0.26f, 12,
            Hex(0x857E7C));
        mesh.Tube(foot + new Vector3(0, 4.45f, 0.36f), foot + new Vector3(0, 4.55f, 0.36f), 0.28f, 0.12f, 12,
            Hex(0x857E7C));
    }

    static void AddWire(Stage stage, Wire wire, List<Perch> perches, List<Perch> seatsForNotes, float gap)
    {
        for (int i = 0; i < PiecesPerWire; i++)
        {
            stage.Solid.Tube(wire.EndOfPiece(i), wire.EndOfPiece(i + 1), Thickness, Thickness, 4, Cable,
                caps: false);
        }
        // No two gaps are the same, or the melody would be all quavers.
        for (float distance = stage.Between(2.8f, 3.4f); distance < wire.Length - 0.5f; distance += gap
            * stage.Between(0.85f, 1.4f))
        {
            var place = wire.PointAt(distance) + new Vector3(0, Thickness, 0);
            bool isTaken = seatsForNotes.Exists(seat => Vector3.Distance(seat.Position, place) < RoomForNote);
            if (!isTaken) perches.Add(new Perch(place, Vector3.UnitY));
        }
    }

    // ---- The song -----------------------------------------------------------------------------------------

    static List<TuneNote> AddNotes(MeshBuilder mesh, Wire[] wires, List<Perch> perches)
    {
        var notes = new List<TuneNote>();
        float distance = FirstNote;
        foreach (var (step, beats) in SpringSong.FirstLine)
        {
            bool isOnLine = step % 2 == 1;
            var feet = isOnLine
                ? AddSwing(mesh, wires[(step + 1) / 2].PointAt(distance))
                : wires[step / 2].PointAt(distance) + new Vector3(0, Thickness, 0);
            notes.Add(new TuneNote(perches.Count, beats));
            perches.Add(new Perch(feet, Vector3.UnitY, Facing: Vector3.UnitZ));
            distance += WidthOf(beats);
        }
        return notes;
    }

    /// <summary>In meters. As in print, a note twice as long gets more room, but not twice as much.</summary>
    static float WidthOf(float beats) => 0.34f + 0.27f * beats;

    /// <summary>A piece of cable bent into a swing. Returns the middle of its seat.</summary>
    static Vector3 AddSwing(MeshBuilder mesh, Vector3 onWire)
    {
        const float halfWidth = 0.20f;
        const float thickness = 0.014f;
        var seat = onWire + new Vector3(0, -WireGap / 2, SwingForward);
        foreach (int side in new[] { -1, 1 })
        {
            var aside = new Vector3(side * halfWidth, 0, 0);
            var bend = onWire + aside + new Vector3(0, 0, SwingForward);
            mesh.Tube(onWire + aside, bend, thickness, thickness, 4, Cable, caps: false);
            mesh.Tube(bend, seat + aside, thickness, thickness, 4, Cable, caps: false);
        }
        mesh.Tube(seat - new Vector3(halfWidth, 0, 0), seat + new Vector3(halfWidth, 0, 0), thickness, thickness, 4,
            Cable);
        return seat + new Vector3(0, thickness, 0);
    }

    // ---- Signs --------------------------------------------------------------------------------------------

    /// <summary>
    /// Some cable that was left over, hung up neatly. The points are the way of a pen, in gaps between two wires, from
    /// the curl in the middle to the dot at the foot; a smooth curve goes through all of them.
    /// </summary>
    static void AddClef(MeshBuilder mesh, Vector3 secondWire)
    {
        Vector3[] pen =
        [
            new(0.02f, -0.45f, 0), new(-0.38f, -0.10f, 0), new(-0.12f, 0.50f, 0), new(0.48f, 0.42f, 0),
                new(0.68f, -0.30f, 0),
            new(0.10f, -1.02f, 0), new(-0.80f, -0.62f, 0), new(-0.98f, 0.45f, 0), new(-0.42f, 1.45f, 0),
                new(0.22f, 2.35f, 0),
            new(0.42f, 3.35f, 0), new(0.16f, 3.95f, 0), new(-0.14f, 3.30f, 0), new(-0.06f, 2.0f, 0),
                new(0.18f, 0.2f, 0),
            new(0.36f, -1.45f, 0), new(0.08f, -2.10f, 0), new(-0.42f, -1.98f, 0), new(-0.40f, -1.55f, 0),
        ];
        BendCable(mesh, secondWire, pen, steps: 90);
        mesh.Ball(secondWire + pen[^1] * WireGap, new(0.12f), detail: 1, Cable);
    }

    /// <summary>One flat, around the middle wire: F major.</summary>
    static void AddFlat(MeshBuilder mesh, Vector3 middleWire)
    {
        BendCable(mesh, middleWire, [new(-0.18f, 1.75f, 0), new(-0.18f, -0.52f, 0)], steps: 1);
        BendCable(mesh, middleWire,
            [new(-0.18f, 0.25f, 0), new(0.10f, 0.48f, 0), new(0.28f, 0.24f, 0), new(0.14f, -0.16f, 0),
                new(-0.18f, -0.52f, 0)],
            steps: 20);
    }

    static void BendCable(MeshBuilder mesh, Vector3 origin, Vector3[] pen, int steps)
    {
        Vector3 PointAt(int step) => origin + Mathematics.PointOnCurve(pen, step * (pen.Length - 1f) / steps) * WireGap;
        for (int step = 0; step < steps; step++)
            mesh.Tube(PointAt(step), PointAt(step + 1), 0.045f, 0.045f, 5, Cable, caps: false);
    }
}
