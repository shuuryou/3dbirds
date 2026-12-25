namespace Birds3D.Shell;

/// <summary>Notices the user coming back: any key or button, the wheel, or a real mouse movement.</summary>
sealed class WakeWatch
{
    const float SettleSeconds = 0.6f;
    const int MouseTolerance = 12;          // pixels; a nudge of the desk does not count
    const int KeyCount = 255;               // Windows numbers every key and mouse button

    readonly bool[] _wasDown = new bool[KeyCount];
    Native.Point _mouseAtStart;
    float _age;
    bool _isArmed;

    public bool IsWoken(float dt, float wheel)
    {
        _age += dt;
        Native.GetCursorPos(out var mouse);
        if (!_isArmed)
        {
            // Ignore the click or key that started us, and the mouse settling.
            if (_age >= SettleSeconds) Arm(mouse);
            return false;
        }
        int moved = Math.Abs(mouse.X - _mouseAtStart.X) + Math.Abs(mouse.Y - _mouseAtStart.Y);
        return wheel != 0 || moved > MouseTolerance || IsNewKeyDown();
    }

    void Arm(Native.Point mouse)
    {
        for (int key = 1; key < KeyCount; key++)
            _wasDown[key] = IsDown(key);
        _mouseAtStart = mouse;
        _isArmed = true;
    }

    /// <summary>A key that has been down since the start does not count until it has been released.</summary>
    bool IsNewKeyDown()
    {
        for (int key = 1; key < KeyCount; key++)
        {
            bool isDown = IsDown(key);
            if (isDown && !_wasDown[key]) return true;
            _wasDown[key] = isDown;
        }
        return false;
    }

    /// <summary>The highest bit says "down now", which makes the number negative.</summary>
    static bool IsDown(int key) => Native.GetAsyncKeyState(key) < 0;
}
