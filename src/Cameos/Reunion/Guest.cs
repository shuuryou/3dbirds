using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// One visitor to the market. A guest is a <see cref="Cameo"/> like any other, with a script of its own, only there are
/// fourteen of them at the same time and none of them waits for another. This is the base for those who are not
/// four-legged; the others have <see cref="AnimalGuest"/>.
/// </summary>
abstract class Guest(Occasion occasion) : Cameo
{
    Screenplay? _script;

    protected Occasion Occasion { get; } = occasion;

    /// <summary>What it looks at when nothing else is going on.</summary>
    protected Vector3? OwnBusiness { get; set; }

    /// <summary>What it looks at now.</summary>
    protected Vector3? Focus => Occasion.Focus(Position, OwnBusiness);

    /// <summary>Guests stay until the lights go out.</summary>
    public override bool Done => false;

    protected abstract IEnumerator<Beat> Play();

    /// <summary>Whatever goes on all the time, whatever the script says.</summary>
    protected abstract void Live(float dt);

    public override void Start(Stage stage, Random rng) { }

    public override void Update(float dt)
    {
        _script ??= new Screenplay(Play());
        _script.Play(dt);
        Live(dt);
    }
}
