using System.Runtime.InteropServices;

namespace Birds3D.Shell;

/// <summary>
/// The few functions of Windows itself that raylib does not offer. Names and constants are those of the Windows
/// documentation, so they can be looked up there.
/// </summary>
static partial class Native
{
    public const int GwlExStyle = -20;

    public const long WsChild = 0x40000000;
    public const long WsVisible = 0x10000000;
    public const long WsClipChildren = 0x02000000;
    public const long WsExToolWindow = 0x80;
    public const long WsExAppWindow = 0x40000;

    public const uint SwpNoZOrder = 0x4;
    public const uint SwpNoActivate = 0x10;
    public const uint SwpFrameChanged = 0x20;
    public const uint SwpShow = 0x40;

    public static readonly nint TopMost = -1;

    public const uint WmQuit = 0x0012;
    public const uint PmRemove = 1;
    const uint AnyInput = 0x04FF;

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Point
    {
        public int X;
        public int Y;
    }

    /// <summary>Something that Windows wants from a window: paint yourself, you were clicked, close.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WindowMessage
    {
        public nint Window;
        public uint Number;
        public nint WParam;
        public nint LParam;
        public uint Time;
        public Point Mouse;
        public uint Private;
    }

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetClientRect(nint window, out Rect rect);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindow(nint window);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindowVisible(nint window);

    [LibraryImport("user32", EntryPoint = "GetWindowLongPtrW")]
    public static partial nint GetWindowLongPtr(nint window, int index);

    [LibraryImport("user32", EntryPoint = "SetWindowLongPtrW")]
    public static partial nint SetWindowLongPtr(nint window, int index, nint value);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height,
        uint flags);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetCursorPos(out Point point);

    [LibraryImport("user32")]
    public static partial short GetAsyncKeyState(int virtualKey);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetForegroundWindow(nint window);

    // ---- Messages -----------------------------------------------------------------------------------------

    /// <summary>Takes the next message of this thread, if there is one.</summary>
    [LibraryImport("user32", EntryPoint = "PeekMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool PeekMessage(out WindowMessage message, nint window, uint first, uint last, uint remove);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool TranslateMessage(in WindowMessage message);

    [LibraryImport("user32", EntryPoint = "DispatchMessageW")]
    public static partial nint DispatchMessage(in WindowMessage message);

    [LibraryImport("user32")]
    private static partial uint MsgWaitForMultipleObjects(uint count, nint handles,
        [MarshalAs(UnmanagedType.Bool)] bool waitForAll, uint milliseconds, uint wakeFor);

    /// <summary>Sleeps, but wakes up at once if a message comes in.</summary>
    public static void WaitForMessage(uint milliseconds) =>
        _ = MsgWaitForMultipleObjects(0, 0, waitForAll: false, milliseconds, AnyInput);
}
