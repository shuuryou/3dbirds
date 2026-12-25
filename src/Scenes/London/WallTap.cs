using System.Numerics;

namespace Birds3D.Scenes.London;

/// <summary>A tap for a garden hose, on a wall.</summary>
/// <param name="Mouth">Where the hose is pushed on.</param>
/// <param name="Outward">Away from the wall; the length is 1.</param>
/// <param name="Height">Of the mouth above the ground, in meters.</param>
readonly record struct WallTap(Vector3 Mouth, Vector3 Outward, float Height);
