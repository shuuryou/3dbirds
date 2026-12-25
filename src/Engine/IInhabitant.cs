namespace Birds3D.Engine;

/// <summary>
/// Somebody who lives in a scene and is not a bird from the flock's own workshop: a colony of penguins, a dog on a
/// chain. It is made of <see cref="Movable"/> pieces, which the stage draws anyway, so all it has to do is move them.
/// A cameo finds it in <see cref="Stage.Inhabitants"/> and may give it a part.
/// </summary>
public interface IInhabitant
{
    /// <param name="dt">Seconds since the last time. Called every frame, also while a cameo runs.</param>
    void Update(float dt);
}
