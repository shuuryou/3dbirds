using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Plane;

/// <summary>
/// A long piece of cloth with a message, and the rope that pulls it. Both wave, so they are built again every frame.
/// Lengths in meters, behind the hook at the tail of the plane; the plane flies to the left, so that we can read it.
/// </summary>
sealed class Banner : IDisposable
{
    const float RopeLength = 5;
    const float FontSize = 3.1f;
    const float CapitalHeight = 0.7f;       // times the size of the font
    const float MarginSide = 1.6f;
    const float HalfHeight = 0.71f * FontSize;
    const float Hem = 0.22f;
    const float PanelLength = 0.8f;
    const float LettersInFront = 0.3f;      // of the cloth, or the two would flicker

    static readonly Vector3 Cloth = Hex(0xFFF6E0);
    static readonly Vector3 HemRed = Hex(0xC8372D);
    static readonly Vector3 Ink = Hex(0x27365E);
    static readonly Vector3 RopeGray = Hex(0x5A5550);

    readonly FlexibleMesh _mesh = new();
    readonly List<Strip> _letters = [];
    readonly float _length;

    /// <param name="message">One line.</param>
    public Banner(string message)
    {
        var letters = Lettering.Cut(message, FontSize);
        const float baseline = -CapitalHeight * FontSize / 2;
        foreach (var strip in letters)
            _letters.Add(Move(strip, RopeLength + MarginSide, baseline));
        float textLength = letters.Count > 0 ? letters.Max(strip => strip.Right) : 0;
        _length = textLength + 2 * MarginSide;
    }

    /// <summary>From the hook to the last corner of the cloth.</summary>
    public float TotalLength => RopeLength + _length;

    static Strip Move(Strip strip, float right, float up) => new(strip.Left + right, strip.Right + right,
        strip.BottomLeft + up, strip.BottomRight + up, strip.TopLeft + up, strip.TopRight + up);

    /// <param name="heightBehind">
    /// How high the plane was when it was as far to the left as this place is behind it: the cloth follows its path.
    /// </param>
    public void Wave(float time, Func<float, float> heightBehind)
    {
        // Every place behind the hook is asked for several times, but a frame needs each only once.
        var gusts = new Dictionary<float, (float Up, float Out)>();
        _mesh.Reshape(mesh =>
        {
            AddRope(mesh, Place);
            mesh.Glow = 0.35f;              // light shines through thin cloth, but not through the ink
            AddCloth(mesh, Place);
            mesh.Glow = 0;
            foreach (var strip in _letters)
            {
                mesh.Quad(
                    Place(strip.Left, strip.BottomLeft, LettersInFront),
                    Place(strip.Right, strip.BottomRight, LettersInFront),
                    Place(strip.Right, strip.TopRight, LettersInFront),
                    Place(strip.Left, strip.TopLeft, LettersInFront), Ink);
            }
        });

        Vector3 Place(float behind, float up, float inFront)
        {
            if (!gusts.TryGetValue(behind, out var gust))
                gusts[behind] = gust = GustAt(behind, time, heightBehind(behind));
            return new Vector3(behind, up + gust.Up, inFront + gust.Out);
        }
    }

    /// <summary>The waves run from the plane to the loose end, and grow on the way.</summary>
    static (float Up, float Out) GustAt(float behind, float time, float height)
    {
        float strength = 0.25f + 0.55f * Mathematics.SmoothStep(0, 30, behind);
        float slow = MathF.Sin(behind * 0.36f - time * 3.1f);
        float quick = MathF.Sin(behind * 0.83f - time * 5.3f);
        return (height + strength * 0.42f * MathF.Sin(behind * 0.27f - time * 2.3f),
            strength * (slow + 0.35f * quick));
    }

    /// <summary>One rope from the hook, which forks to the two corners of the cloth, and a pole between them.</summary>
    void AddRope(MeshBuilder mesh, Func<float, float, float, Vector3> place)
    {
        const float fork = RopeLength * 0.45f;
        var hook = Vector3.Zero;
        var knot = place(fork, 0, 0);
        var top = place(RopeLength, HalfHeight, 0);
        var bottom = place(RopeLength, -HalfHeight, 0);
        mesh.Tube(hook, knot, 0.09f, 0.09f, 4, RopeGray);
        mesh.Tube(knot, top, 0.09f, 0.09f, 4, RopeGray);
        mesh.Tube(knot, bottom, 0.09f, 0.09f, 4, RopeGray);
        mesh.Tube(top, bottom, 0.13f, 0.13f, 5, RopeGray);
    }

    void AddCloth(MeshBuilder mesh, Func<float, float, float, Vector3> place)
    {
        int panels = (int)MathF.Ceiling(_length / PanelLength);
        float inner = HalfHeight - Hem;
        for (int panel = 0; panel < panels; panel++)
        {
            float left = RopeLength + _length * panel / panels;
            float right = RopeLength + _length * (panel + 1) / panels;
            AddPanel(left, right, inner, HalfHeight, HemRed);
            AddPanel(left, right, -inner, inner, Cloth);
            AddPanel(left, right, -HalfHeight, -inner, HemRed);
        }

        void AddPanel(float left, float right, float low, float high, Vector3 color) =>
            mesh.Quad(place(left, low, 0), place(right, low, 0), place(right, high, 0), place(left, high, 0), color);
    }

    public void Draw(Renderer renderer, Matrix4x4 atHook) => _mesh.Draw(renderer, atHook);

    public void Dispose() => _mesh.Dispose();
}
