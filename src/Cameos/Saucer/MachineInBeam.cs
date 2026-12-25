using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;

namespace Birds3D.Cameos.Saucer;

/// <summary>
/// What the visitors do to the <see cref="VendingMachine"/> of the scene: it gets kicked, picked up, shaken, and put
/// back.
/// </summary>
sealed class MachineInBeam(VendingMachine machine)
{
    readonly Matrix4x4 _home = machine.Place;
    float _wobble;                              // radians, just after a kick
    float _wobbleTime = 10;
    float _flickerLeft;                         // seconds
    float _time;

    /// <summary>Meters off the ground.</summary>
    public float Height { get; set; }

    /// <summary>Radians about the line from front to back: half a turn is upside down.</summary>
    public float Roll { get; set; }

    /// <summary>Radians about its own axis, from where it used to face.</summary>
    public float Turn { get; set; }

    /// <summary>Meters; for shaking.</summary>
    public float Shake { get; set; }

    /// <summary>False when it is thinking about a coin.</summary>
    public bool IsOn { get; set; } = true;

    /// <summary>The middle of it.</summary>
    public Vector3 Middle => ToWorld(new Vector3(0, VendingMachine.Height / 2, 0));

    public Vector3 ToWorld(Vector3 local) => Vector3.Transform(local, machine.Place);

    /// <summary>Which way it faces at the beginning, in radians.</summary>
    public float Yaw
    {
        get
        {
            var front = Vector3.TransformNormal(Vector3.UnitZ, _home);
            return MathF.Atan2(front.X, front.Z);
        }
    }

    /// <summary>A blow against the foot: it tips back a little, rocks, and settles. The light does not like
    /// it.</summary>
    public void Knock()
    {
        _wobble = 0.075f;
        _wobbleTime = 0;
        Flicker(1.3f);
    }

    public void Flicker(float seconds) => _flickerLeft = seconds;

    public void Update(float dt)
    {
        _time += dt;
        _wobbleTime += dt;
        _flickerLeft = MathF.Max(0, _flickerLeft - dt);
        float rocking = _wobble * MathF.Exp(-3.2f * _wobbleTime) * MathF.Abs(MathF.Cos(_wobbleTime * 11));

        // It turns about its middle in the air, but rocks on its back edge when it stands on the ground.
        var middle = new Vector3(0, VendingMachine.Height / 2, 0);
        var backEdge = new Vector3(0, 0, -VendingMachine.HalfDepth);
        machine.Place = Matrix4x4.CreateTranslation(-backEdge)
            * Matrix4x4.CreateRotationX(-rocking)
            * Matrix4x4.CreateTranslation(backEdge - middle)
            * Matrix4x4.CreateRotationZ(Roll)
            * Matrix4x4.CreateRotationY(Turn)
            * Matrix4x4.CreateTranslation(middle)
            * _home
            * Matrix4x4.CreateTranslation(0, Height + Shake, 0);

        bool isDark = !IsOn || _flickerLeft > 0 && Mathematics.Noise(_time * 21, 5) < 0.5f;
        machine.Power = isDark ? 0.05f : 1;
        machine.MoveLights();
    }
}
