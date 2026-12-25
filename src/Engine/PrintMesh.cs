using System.Numerics;
using System.Runtime.InteropServices;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>
/// All the prints of a scene on the graphics card, in one mesh. A print is no shape: it is a flat, empty rectangle that
/// lies on the ground, and for each of its pixels the shader works out whether a toe has been there (prints.frag). Such
/// a thing is called a decal. A handful of triangles per print, and still sharp in a close-up.
/// <para>
/// A print that has been made never moves again, and the shader lets it fade by itself, from the time at which it was
/// made. So only a new print has to be copied to the card, and in most frames there is none.
/// </para>
/// </summary>
public sealed class PrintMesh : IDisposable
{
    const int Tiles = 2;                    // along each side: a large print has to bend with the ground
    const int CornersPerPrint = Tiles * Tiles * 6;
    const float Margin = 0.80f;             // from the middle of a foot to the edge, in foot sizes: room for the rim
    const float LineMargin = 1.1f;          // the same for a line, in line widths

    // The numbers under which raylib knows the lists of a mesh.
    const int PositionBuffer = 0;
    const int TexCoordBuffer = 1;
    const int NormalBuffer = 2;
    const int TangentBuffer = 4;
    const int TexCoord2Buffer = 5;

    /// <summary>The corners of all triangles of a rectangle, as (right, forward) between -1 and 1.</summary>
    static readonly Vector2[] Corners = [.. TileCorners()];

    static IEnumerable<Vector2> TileCorners()
    {
        // Two triangles per tile, in tile sizes.
        Vector2[] ofOneTile = [new(0, 0), new(1, 0), new(1, 1), new(0, 0), new(1, 1), new(0, 1)];
        for (int tile = 0; tile < Tiles * Tiles; tile++)
        {
            foreach (var corner in ofOneTile)
                yield return (new Vector2(tile % Tiles, tile / Tiles) + corner) * 2 / Tiles - Vector2.One;
        }
    }

    readonly Stage _stage;
    readonly Footprints _prints;
    readonly MeshBuilder _shape = new();
    readonly Mesh _mesh;
    int _changesSeen;

    public PrintMesh(Stage stage, Footprints prints)
    {
        _stage = stage;
        _prints = prints;
        int count = Footprints.Most + prints.OldOnes.Count;
        for (int i = 0; i < count * CornersPerPrint; i++)
        {
            _shape.Raw(Vector3.Zero, Vector3.UnitY, Vector3.One, default);
            _shape.Tangents.Add(default);
            _shape.MoreExtras.Add(default);
        }
        for (int i = 0; i < prints.OldOnes.Count; i++)
            LayOut(prints.OldOnes[i], Footprints.Most + i);
        _mesh = _shape.Upload(willChange: true);
    }

    public void Draw(Renderer renderer)
    {
        if (_prints.Pressed == 0 && _prints.OldOnes.Count == 0) return;
        if (_changesSeen != _prints.Changes) CopyWhatIsNew();
        _changesSeen = _prints.Changes;
        renderer.DrawPrints(_mesh, _prints);
    }

    void CopyWhatIsNew()
    {
        for (int slot = 0; slot < Footprints.Most; slot++)
        {
            if (!_prints.IsChanged[slot]) continue;
            _prints.IsChanged[slot] = false;
            LayOut(_prints.Fresh[slot], slot);
            Copy(PositionBuffer, _shape.Positions, slot);
            Copy(NormalBuffer, _shape.Normals, slot);
            Copy(TexCoordBuffer, _shape.Extras, slot);
            Copy(TangentBuffer, _shape.Tangents, slot);
            Copy(TexCoord2Buffer, _shape.MoreExtras, slot);
        }
    }

    void Copy<T>(int buffer, List<T> values, int slot) where T : unmanaged
    {
        int first = slot * CornersPerPrint;
        var corners = CollectionsMarshal.AsSpan(values).Slice(first, CornersPerPrint);
        Raylib.UpdateMeshBuffer<T>(_mesh, buffer, corners, first * Marshal.SizeOf<T>());    // the card counts in bytes
    }

    /// <summary>
    /// Every corner lies on the ground by itself, so the print follows the slope. The slots of the mesh carry what the
    /// shader has to know: where a corner is on the print, measured in foot sizes, and which print it is.
    /// </summary>
    void LayOut(Print print, int slot)
    {
        var forward = print.Forward;
        var right = new Vector3(forward.Z, 0, -forward.X);
        var normal = GroundNormal(print.Place);
        for (int i = 0; i < CornersPerPrint; i++)
        {
            var onPrint = print.IsLine
                ? new Vector2(Corners[i].X * LineMargin, (Corners[i].Y + 1) / 2 * print.Length / print.Size)
                : Corners[i] * Margin;
            var place = print.Place + (right * onPrint.X + forward * onPrint.Y) * print.Size;
            int corner = slot * CornersPerPrint + i;
            _shape.Positions[corner] = _stage.OnGround(place.X, place.Z);
            _shape.Normals[corner] = normal;
            _shape.Extras[corner] = onPrint;
            _shape.Tangents[corner] = new Vector4((int)print.Shape, print.Size, print.Born, print.Number);
            _shape.MoreExtras[corner] = new Vector2(print.Strength, 0);
        }
    }

    Vector3 GroundNormal(Vector3 place)
    {
        const float step = 0.25f;           // meters
        float slopeX = _stage.Ground(place.X + step, place.Z) - _stage.Ground(place.X - step, place.Z);
        float slopeZ = _stage.Ground(place.X, place.Z + step) - _stage.Ground(place.X, place.Z - step);
        return Vector3.Normalize(new Vector3(-slopeX, 2 * step, -slopeZ));
    }

    public void Dispose() => Raylib.UnloadMesh(_mesh);
}
