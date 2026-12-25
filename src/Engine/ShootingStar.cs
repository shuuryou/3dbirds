using System.Numerics;

namespace Birds3D.Engine;

/// <summary>A shooting star at one moment. It is so far away that it has no place, only directions.</summary>
/// <param name="Head">Where the bright end is, as a direction from the camera, 1 long.</param>
/// <param name="Tail">Where the tail ends, in the same way.</param>
/// <param name="Brightness">0 to 1.</param>
public readonly record struct ShootingStar(Vector3 Head, Vector3 Tail, float Brightness);
