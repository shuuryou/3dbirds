namespace Birds3D.Engine;

/// <summary>
/// Tells the world shader how to treat what is drawn next. The numbers are repeated at the top of world.vert and
/// world.frag, each with those that it needs; keep the three in step.
/// </summary>
public enum SurfaceKind { Solid = 0, Bird = 1, Water = 2, Flakes = 3, Smoke = 4, Halo = 5, Surf = 6, Glossy = 7,
    Sheer = 8, Ice = 9 }
