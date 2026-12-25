using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos;

/// <summary>Scripted event triggered once during a pause between flock crossings.</summary>
public abstract class Cameo : IDisposable
{
    /// <summary>Runs on a background thread, long before the cameo appears: no window or graphics card here.</summary>
    public abstract void Start(Stage stage, Random rng);

    /// <summary>
    /// Called when the flock settles. Retain the flock for scripted interactions such as Scare.
    /// </summary>
    public virtual void Enter(Flock flock) { }
    public abstract void Update(float dt);

    /// <summary>Called for the shadow pass and the visible pass alike.</summary>
    public abstract void Draw(Renderer renderer);

    /// <summary>Draw translucent geometry after opaque objects. This pass does not cast shadows.</summary>
    public virtual void DrawTransparent(Renderer renderer) { }
    public abstract bool Done { get; }

    /// <summary>Focus point for birds watching the cameo.</summary>
    public abstract Vector3 Position { get; }

    /// <summary>While this is false the birds have not seen it yet, and carry on with what they were doing.</summary>
    public virtual bool IsNoticed => true;

    /// <summary>
    /// True for a guest that is part of the picture before its turn comes, and stays when it is over. It is drawn all
    /// the time, and outside its turn <see cref="Idle"/> is called instead of <see cref="Update"/>.
    /// </summary>
    public virtual bool IsAlwaysThere => false;
    public virtual void Idle(float dt) { }

    /// <summary>Frees the meshes, if any were uploaded. Called before the window closes.</summary>
    public abstract void Dispose();

    /// <summary>One of the given cameos, if there are any.</summary>
    public static Cameo? Pick(IReadOnlyList<Func<Cameo>> cameos, Random rng) =>
        cameos.Count == 0 ? null : cameos[rng.Next(cameos.Count)]();
}
