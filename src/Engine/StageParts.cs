using System.Numerics;
using Birds3D.TimeOfDay;

namespace Birds3D.Engine;

// The small records that a Stage is made of.

/// <summary>
/// Something that moves by itself, such as the sails of a mill. Pose gives its transform at a time in seconds.
/// </summary>
/// <param name="Kind">
/// What it is made of; <see cref="SurfaceKind.Glossy"/> for the lacquer of a boat. A <see cref="SurfaceKind.Halo"/> is
/// light in the air: it is drawn last, with everything see-through, and throws no shadow.
/// </param>
/// <param name="Tint">
/// Multiplies its colors, and its glow, at a time in seconds. The fourth number is the opacity of a halo. This is how
/// a light goes on and off without touching the mesh.
/// </param>
public sealed record Prop(MeshBuilder Mesh, Func<float, Matrix4x4> Pose, SurfaceKind Kind = SurfaceKind.Solid,
    Func<float, Vector4>? Tint = null);

/// <summary>
/// Something that stands in a scene like any other piece, until a cameo comes along and picks it up. The scene puts it
/// on <see cref="Stage.Movables"/>; the cameo looks for it there and changes its Place.
/// </summary>
public class Movable(MeshBuilder mesh, Matrix4x4 place)
{
    public MeshBuilder Mesh { get; } = mesh;
    public Matrix4x4 Place { get; set; } = place;

    /// <summary>Multiplies its colors, and its glow.</summary>
    public Vector4 Tint { get; set; } = Vector4.One;
}

/// <summary>Snow, falling leaves, or rain. Size in meters, Fall in meters per second.</summary>
/// <param name="Streak">
/// For rain: how long each drop looks, in meters. A drop falls too fast for the eye, which only sees the line that it
/// draws. Size is then the width of that line.
/// </param>
/// <param name="Glow">
/// For snow over a square full of lamps, which would otherwise be dark against the lit windows behind it.
/// </param>
/// <param name="Switch">What that glow hangs on, if those lamps are not always lit.</param>
public sealed record Flakes(int Count, float Size, Vector3 Fall, Vector3 Color, bool Leaf = false, float Streak = 0,
    float Glow = 0, LightSwitch? Switch = null);

/// <summary>
/// Petals or leaves that sit so loosely that a bird shakes them off; see <see cref="Flocking.Perch.Sheds"/> and
/// <see cref="Flutter"/>.
/// </summary>
/// <param name="Size">Half the length of one, in meters.</param>
/// <param name="Drift">Meters per second: how they sink, and where the wind takes them meanwhile.</param>
/// <param name="PerTakeOff">How many come down when one bird leaves.</param>
/// <param name="Glow">A little of it makes thin petals look as if the sun shines through.</param>
public sealed record LooseLeaves(Vector3[] Colors, float Size, Vector3 Drift, int PerTakeOff, float Glow = 0);

/// <summary>The top of a chimney. Drift is the direction in which the wind takes the smoke.</summary>
public sealed record SmokeSource(Vector3 Position, float Size, Vector3 Drift);

/// <summary>
/// A long, soft cloud that lies in a valley and drifts to and fro. A few of them behind each other, with hills in
/// between, give more depth than any fog, because they hide one thing and not the next.
/// </summary>
/// <param name="Size">Half the width, height and depth in meters.</param>
/// <param name="Opacity">Of the thickest part, 0..1.</param>
public sealed record MistBank(Vector3 Position, Vector3 Size, Vector3 Color, float Opacity);

/// <summary>A flat sheet of water at a height in meters; ground below it is under water.</summary>
/// <param name="Chop">0 is a mirror, 1 a breeze. Between 1 and 2 there is so much wind that the waves have white tops.
/// </param>
/// <param name="ReflectsWorld">
/// All water reflects the sky. With this it also reflects what stands around it, see <see cref="WaterMirror"/>. The
/// scene is then drawn once more per frame, so use it where there is something to see: city lights, trees on a bank.
/// </param>
/// <param name="Rain">0 is dry; 1 is a shower that covers it with rings.</param>
/// <param name="Sheen">
/// The least share of the light that it mirrors. Clear water seen from above returns hardly anything, so 0 is right for
/// a lake. A puddle on black tar has nothing else to show, and to our eyes it is a mirror: 0.4.
/// </param>
/// <param name="Area">
/// Two opposite corners as (x, z), for water that does not run to the horizon: a pond, or puddles on a roof.
/// </param>
public sealed record Water(float Level, Vector3 Color, float Chop = 1, bool ReflectsWorld = false, float Rain = 0,
    float Sheen = 0, (Vector2 From, Vector2 To)? Area = null);
