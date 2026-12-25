using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A spruce or fir: a trunk with a stack of ragged, star-shaped cones around it.</summary>
public static class Conifer
{
    const int BranchesPerLayer = 9;
    const int RimPoints = BranchesPerLayer * 2;     // a branch tip, the notch beside it, the next tip...
    const float CrownShare = 0.82f;                 // the part of the height that carries branches

    static readonly Vector3 Bark = Hex(0x4A3A30);
    static readonly Vector3 DefaultGreen = Hex(0x2F4A3A);
    static readonly Vector3 SnowColor = Hex(0xF4F8FF);

    /// <param name="snow">How thickly the branches are covered, 0..1.</param>
    /// <param name="perches">Receives the places where birds can sit; leave out for background trees.</param>
    /// <param name="hasFreeTip">Whether a bird can sit on the very top. Not where a star stands already.</param>
    /// <returns>The branches, for whoever wants to hang something on them.</returns>
    public static Crown Add(Stage stage, Vector3 at, float height, float snow, List<Perch>? perches = null,
        Vector3? green = null, bool hasFreeTip = true)
    {
        var mesh = stage.Solid;
        var needles = (green ?? DefaultGreen).Jitter(stage.Rng, 0.14f);
        float crownRadius = height * stage.Between(0.21f, 0.26f);
        int layerCount = Math.Clamp((int)(height * 0.8f), 5, 10);
        var layers = new Layer[layerCount];

        mesh.Tube(at + new Vector3(0, -0.3f, 0), at + new Vector3(0, height * 0.5f, 0),
            height * 0.024f + 0.04f, 0.05f, 6, Bark);
        for (int i = 0; i < layerCount; i++)
        {
            float up = i / (float)layerCount;       // 0 for the lowest layer, almost 1 for the top
            var layer = new Layer(
                Foot: at,
                Bottom: height * (0.10f + CrownShare * up),
                Radius: crownRadius * MathF.Pow(1 - up, 0.85f) * stage.Between(0.92f, 1.08f) + 0.1f,
                Height: height * CrownShare / layerCount * 1.75f,
                Spin: stage.Between(0, 6));
            layers[i] = layer;

            mesh.Sway = 0.1f + 0.5f * up;
            AddNeedles(stage, layer, needles * (0.82f + 0.3f * up), snow);
            if (perches != null && i < layerCount - 1) AddPerches(layer, perches);
        }
        mesh.Sway = 0;
        var crown = new Crown(layers);
        if (!hasFreeTip) return crown;

        float top = height * 0.92f + height * CrownShare / layerCount * 0.93f;
        perches?.Add(new Perch(at + new Vector3(0, top, 0), Vector3.UnitY));
        return crown;
    }

    static void AddNeedles(Stage stage, Layer layer, Vector3 color, float snow)
    {
        var mesh = stage.Solid;
        var underside = layer.Foot + new Vector3(0, layer.Bottom + layer.Height * 0.35f, 0);
        for (int i = 0; i < RimPoints; i++)
        {
            var rim = layer.Rim(i);
            var nextRim = layer.Rim(i + 1);
            var shade = color * (i % 2 == 0 ? 1f : 0.9f);
            mesh.Tri(layer.Apex, rim, nextRim, shade * 1.1f, shade, shade);
            mesh.Tri(underside, rim, nextRim, shade * 0.5f);

            if (snow > 0 && stage.Rng.NextSingle() < 0.55f + snow * 0.5f)
                AddSnow(stage, layer.Apex, rim, nextRim, snow);
        }
    }

    /// <summary>A white triangle floating just above the green one, reaching part of the way down.</summary>
    static void AddSnow(Stage stage, Vector3 apex, Vector3 rim, Vector3 nextRim, float snow)
    {
        float cover = 0.55f + 0.33f * snow * stage.Between(0.7f, 1.05f);
        var lift = new Vector3(0, 0.07f, 0);
        stage.Solid.Tri(
            apex + new Vector3(0, 0.05f, 0),
            Vector3.Lerp(apex, rim, cover) + lift,
            Vector3.Lerp(apex, nextRim, cover) + lift,
            SnowColor);
    }

    /// <summary>One on every branch, except those at the back where nobody would see the bird.</summary>
    static void AddPerches(Layer layer, List<Perch> perches)
    {
        for (int i = 0; i < RimPoints; i += 2)
        {
            var spot = layer.Rim(i, 0.86f, 0.10f + layer.Height * 0.10f);
            var outward = Vector3.Normalize((spot - layer.Foot) with { Y = 0 });
            if (outward.Z > -0.25f)
                perches.Add(new Perch(spot, Vector3.Normalize(outward + new Vector3(0, 0.3f, 0))));
        }
    }

    /// <summary>Knows where the branches of a finished tree are. Layer 0 is the lowest one.</summary>
    public sealed class Crown
    {
        readonly Layer[] _layers;

        internal Crown(Layer[] layers) => _layers = layers;

        public int Layers => _layers.Length;
        public static int TipsPerLayer => BranchesPerLayer;

        /// <summary>The outer end of a branch, which hangs down a little.</summary>
        public Vector3 Tip(int layer, int branch) => _layers[layer].Rim(branch * 2);

        /// <summary>A place on top of the needles.</summary>
        /// <param name="angle">Around the trunk, in radians.</param>
        /// <param name="outward">0 is at the trunk, 1 at the jagged edge.</param>
        public Vector3 OnNeedles(int layer, float angle, float outward)
        {
            var cone = _layers[layer];
            float place = (angle - cone.Spin) / (MathF.PI / BranchesPerLayer);
            int rim = (int)MathF.Floor(place);
            var edge = Vector3.Lerp(cone.Rim(rim), cone.Rim(rim + 1), place - rim);
            return Vector3.Lerp(cone.Apex, edge, outward);
        }
    }

    /// <summary>One cone of branches. Lengths in meters, Spin in radians.</summary>
    internal readonly record struct Layer(Vector3 Foot, float Bottom, float Radius, float Height, float Spin)
    {
        public Vector3 Apex => Foot + new Vector3(0, Bottom + Height, 0);

        /// <summary>
        /// A point on the jagged edge. Even numbers are branch tips, odd ones the notches in between.
        /// </summary>
        public Vector3 Rim(int i, float scale = 1, float lift = 0)
        {
            bool isTip = i % 2 == 0;
            float angle = Spin + i * MathF.PI / BranchesPerLayer;
            float reach = Radius * scale * (isTip ? 1 : 0.72f);
            float droop = (isTip ? -0.10f : 0.12f) * Radius * 0.5f;
            return Foot + OnCircle(angle, reach, Bottom + lift + droop);
        }
    }
}
