using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Market;

/// <summary>
/// The star on top of the big tree. Everything on the square is lit, only the star is not: somebody has forgotten to
/// push in the plug, and the plug is twelve meters up. Whoever gets there can set <see cref="IsLit"/>.
/// </summary>
public sealed class TreeStar : IInhabitant
{
    const float OuterRadius = 0.72f;        // meters
    const float InnerRadius = 0.30f;
    const float Thickness = 0.15f;
    const float SecondsToFlash = 0.12f;

    static readonly Vector3 Light = Hex(0xFFDF94);
    static readonly Vector3 Glass = Hex(0xEBC684);

    /// <summary>A size of nothing: whatever is drawn with it cannot be seen.</summary>
    static readonly Matrix4x4 Nowhere = Matrix4x4.CreateScale(0);

    float _litFor = -1;                     // seconds; below zero it is dark

    /// <summary>The middle of it.</summary>
    public Vector3 Position { get; }

    public bool IsLit => _litFor >= 0;

    TreeStar(Vector3 position) => Position = position;

    public static TreeStar Add(Stage stage, Vector3 position)
    {
        var star = new TreeStar(position);
        var place = Matrix4x4.CreateTranslation(position);
        // There are two of them, one of pale amber glass and one that shines, and only one has a size at a time.
        stage.Props.Add(new Prop(BuildStar(Glass, glow: 0.10f), _ => star.IsLit ? Nowhere : place));
        stage.Props.Add(new Prop(BuildStar(Light, glow: 1.9f), _ => star.IsLit ? place : Nowhere,
            Tint: _ => new Vector4(new Vector3(star.Brightness), 1)));
        stage.Props.Add(new Prop(BuildRays(), time => Matrix4x4.CreateRotationZ(0.10f * MathF.Sin(time * 0.6f)) * place,
            SurfaceKind.Halo, _ => new Vector4(1, 1, 1, 0.34f * star.Brightness)));
        // A Lamp can have a halo of its own, but that one does not go out with it.
        stage.Props.Add(new Prop(BuildHalo(), _ => place, SurfaceKind.Halo,
            _ => new Vector4(1, 1, 1, 0.55f * star.Brightness)));
        stage.Lamps.Add(new Lamp(position + new Vector3(0, 0.3f, 1.6f), Light, Power: 58, Reach: 16,
            Dimmer: _ => star.Brightness));
        stage.Inhabitants.Add(star);
        return star;
    }

    public void SwitchOn() => _litFor = MathF.Max(_litFor, 0);

    public void Update(float dt)
    {
        if (IsLit) _litFor += dt;
    }

    /// <summary>Old bulbs come on with a flash, sink back a little, and then stay.</summary>
    float Brightness
    {
        get
        {
            if (!IsLit) return 0;
            float rise = Mathematics.SmoothStep(0, SecondsToFlash, _litFor);
            float flash = 0.75f * MathF.Exp(-2.2f * _litFor);
            return rise * (1 + flash);
        }
    }

    /// <summary>Ten corners, near and far in turn, and a middle that stands out on both sides.</summary>
    static MeshBuilder BuildStar(Vector3 facets, float glow)
    {
        const int corners = 10;
        var mesh = new MeshBuilder { Glow = glow };
        Vector3 Corner(int i)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / corners);
            return new Vector3(sin, cos, 0) * (i % 2 == 0 ? OuterRadius : InnerRadius);
        }
        for (int i = 0; i < corners; i++)
        {
            var color = i % 2 == 0 ? facets : facets * 0.80f;        // two shades, or it would look like a biscuit
            mesh.Tri(new(0, 0, Thickness), Corner(i), Corner(i + 1), color);
            mesh.Tri(new(0, 0, -Thickness), Corner(i), Corner(i + 1), color);
        }
        return mesh;
    }

    static MeshBuilder BuildHalo()
    {
        var mesh = new MeshBuilder();
        mesh.Ball(Vector3.Zero, new(3.2f), detail: 3, Light);
        return mesh;
    }

    /// <summary>Long thin rays in the air around it, which fade toward the end.</summary>
    static MeshBuilder BuildRays()
    {
        const int rays = 10;
        var mesh = new MeshBuilder { Glow = 1 };
        for (int i = 0; i < rays; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / rays);
            var outward = new Vector3(sin, cos, 0);
            var across = new Vector3(cos, -sin, 0) * 0.10f;
            float length = i % 2 == 0 ? 2.5f : 1.3f;
            mesh.Tri(outward * 0.3f - across, outward * 0.3f + across, outward * length, Light, Light, Light * 0.1f);
        }
        return mesh;
    }
}
