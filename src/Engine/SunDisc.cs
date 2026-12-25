using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// The sun just above the horizon. Its light then has to cross forty times as much air as at noon. The air scatters
/// blue and green away, and what is left is red, and weak enough to look at. It is not really larger than at noon;
/// that is what our own eyes make of it, and so does this.
/// </summary>
/// <param name="Radius">In degrees. The real one is 0.27, wherever it stands.</param>
/// <param name="Power">Brightness; much above 3 the color bleaches to white.</param>
/// <param name="Seas">
/// Makes a full moon of it: how much darker the seas are than the rest of its face, 0..1. A sun has none. By night the
/// moon is the "sun" of a scene: all the light comes from there, and the shadows point away from it.
/// </param>
public sealed record SunDisc(float Radius, Vector3 Color, float Power, float Seas = 0);
