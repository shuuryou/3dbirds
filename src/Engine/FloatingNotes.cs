using System.Numerics;
using Birds3D.Flocking;
using Raylib_cs;
using static Birds3D.Engine.Paint;

namespace Birds3D.Engine;

/// <summary>
/// There is no sound, so one has to see it: whenever a bird of the <see cref="Choir"/> sings, its note rises into the
/// air. It is the note that is meant, with a flag, with a dot or hollow, and not just any.
/// </summary>
sealed class FloatingNotes(Stage stage, Flock flock) : IDisposable
{
    const float Size = 1.3f;                // compared with the shapes below
    const float LifeSeconds = 1.9f;
    const float GrowSeconds = 0.16f;
    const float ShrinkSeconds = 0.45f;
    const float RisesBy = 1.15f;            // meters
    const float SwaysBy = 0.09f;            // meters to either side
    const float AboveHead = 0.42f;          // meters above the middle of the bird
    const float InFront = 0.35f;            // meters in front of it, clear of the wires

    static readonly Vector3 Cream = Hex(0xFFF0C4);

    readonly record struct Note(Vector3 Start, float Beats, float Age);

    readonly List<Note> _notes = [];
    readonly Dictionary<float, Mesh> _meshes = [];      // by length in beats

    public void Update(float dt)
    {
        for (int i = 0; i < _notes.Count; i++)
            _notes[i] = _notes[i] with { Age = _notes[i].Age + dt };
        _notes.RemoveAll(note => note.Age >= LifeSeconds);
        if (flock.JustSung is not var (singer, beats)) return;
        var start = singer.Seat + new Vector3(0, AboveHead, InFront);
        _notes.Add(new Note(start, beats, Age: 0));
    }

    public void Draw(Renderer renderer)
    {
        foreach (var note in _notes)
        {
            if (!_meshes.TryGetValue(note.Beats, out var mesh))
                _meshes[note.Beats] = mesh = Write(note.Beats).Upload();
            renderer.Draw(mesh, PlaceOf(note));
        }
    }

    /// <summary>Pops up, floats away like a bubble, and is gone before it is out of breath.</summary>
    Matrix4x4 PlaceOf(Note note)
    {
        float size = Size * Mathematics.SmoothStep(0, GrowSeconds, note.Age)
            * Mathematics.SmoothStep(LifeSeconds, LifeSeconds - ShrinkSeconds, note.Age);
        float progress = note.Age / LifeSeconds;
        float risen = RisesBy * (1 - (1 - progress) * (1 - progress));      // fast at first
        float sway = MathF.Sin(note.Age * 4.2f);
        var place = note.Start + new Vector3(SwaysBy * sway, risen, 0);
        var toViewer = stage.View.Eye - place;
        return Matrix4x4.CreateScale(MathF.Max(size, 1e-3f))
            * Matrix4x4.CreateRotationZ(-0.13f * sway)
            * Matrix4x4.CreateRotationY(MathF.Atan2(toViewer.X, toViewer.Z))
            * Matrix4x4.CreateTranslation(place);
    }

    // ---- The shapes, in meters, around the head of the note -----------------------------------------------

    /// <param name="beats">1 is a crotchet.</param>
    static MeshBuilder Write(float beats)
    {
        const float stemX = 0.105f;
        const float stemTop = 0.50f;
        var mesh = new MeshBuilder { Glow = 1 };
        bool isHollow = beats >= 2;
        bool hasFlag = beats < 1;
        bool hasDot = beats is 1.5f or 3;

        mesh.At(Matrix4x4.CreateRotationZ(0.36f), () => AddHead(mesh, isHollow));
        mesh.Tube(new(stemX, 0.03f, 0), new(stemX, stemTop, 0), 0.020f, 0.020f, 6, Cream);
        if (hasFlag)
        {
            mesh.Hose([new(stemX, stemTop - 0.02f, 0), new(stemX + 0.06f, 0.38f, 0), new(stemX + 0.15f, 0.29f, 0),
                new(stemX + 0.16f, 0.19f, 0), new(stemX + 0.11f, 0.10f, 0)],
                [0.036f, 0.042f, 0.034f, 0.022f, 0.006f], sides: 6, Cream);
        }
        if (hasDot) mesh.Ball(new(0.22f, 0, 0), new(0.038f), detail: 1, Cream);
        return mesh;
    }

    static void AddHead(MeshBuilder mesh, bool isHollow)
    {
        const float halfWidth = 0.125f;
        const float halfHeight = 0.088f;
        if (!isHollow)
        {
            mesh.Ball(Vector3.Zero, new(halfWidth, halfHeight, 0.045f), detail: 2, Cream);
            return;
        }
        const int pieces = 16;
        Vector3 PointAt(int piece)
        {
            float angle = piece * MathF.Tau / pieces;
            return new Vector3(MathF.Cos(angle) * halfWidth, MathF.Sin(angle) * halfHeight, 0) * 0.88f;
        }
        for (int piece = 0; piece < pieces; piece++)
            mesh.Tube(PointAt(piece), PointAt(piece + 1), 0.024f, 0.024f, 5, Cream);
    }

    public void Dispose()
    {
        foreach (var mesh in _meshes.Values)
            Raylib.UnloadMesh(mesh);
        _meshes.Clear();
    }
}
