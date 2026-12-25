using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Birds3D.Shell;

/// <summary>
/// Our window inside the little monitor of the Windows dialog. It is as plain as a window can be: a child of the one
/// that Windows gave us, black at first, that shows whatever picture it was given last. Raylib does not know it.
/// <para>
/// Windows ends a preview by closing this window and nothing else, because its own lives as long as the dialog. So
/// "am I still open?" is the question that <see cref="PreviewMode"/> keeps asking.
/// </para>
/// </summary>
sealed class PreviewWindow : NativeWindow, IDisposable
{
    // Messages of Windows, under the names they have in its documentation.
    const int WmPaint = 0x000F;
    const int WmEraseBackground = 0x0014;

    readonly nint _host;
    Bitmap? _picture;

    /// <param name="host">The window that came with /p.</param>
    public PreviewWindow(nint host)
    {
        _host = host;
        Size = SizeOf(host);
        CreateHandle(new CreateParams
        {
            Caption = "3D Birds preview",
            Parent = host,
            Width = Size.Width,
            Height = Size.Height,
            Style = unchecked((int)(Native.WsChild | Native.WsVisible | Native.WsClipChildren)),
        });
    }

    public Size Size { get; private set; }

    /// <summary>False once Windows has closed this window, or the one around it. Its handle is gone then.</summary>
    public bool IsOpen => Handle != 0 && Native.IsWindow(_host);

    /// <summary>The dialog starts us first and shows the little monitor later.</summary>
    public bool IsVisible => Native.IsWindowVisible(_host);

    /// <summary>Fills the window around us again, in case that has changed its size.</summary>
    public void FollowHost()
    {
        var size = SizeOf(_host);
        if (size == Size) return;
        Size = size;
        Native.SetWindowPos(Handle, 0, 0, 0, size.Width, size.Height, Native.SwpNoActivate | Native.SwpNoZOrder);
    }

    /// <param name="pixels">From left to right and from top to bottom, four bytes each: red, green, blue, alpha.
    /// </param>
    public void Show(ReadOnlySpan<byte> pixels, int width, int height)
    {
        if (_picture?.Width != width || _picture.Height != height)
        {
            _picture?.Dispose();
            _picture = new Bitmap(width, height, PixelFormat.Format32bppRgb);
        }
        CopyPixels(pixels, _picture);
        Paint();
    }

    /// <summary>Raylib puts red first and Windows puts blue first, so the two change places.</summary>
    static unsafe void CopyPixels(ReadOnlySpan<byte> pixels, Bitmap picture)
    {
        var everything = new Rectangle(0, 0, picture.Width, picture.Height);
        var data = picture.LockBits(everything, ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        var target = new Span<byte>((void*)data.Scan0, pixels.Length);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            target[i] = pixels[i + 2];
            target[i + 1] = pixels[i + 1];
            target[i + 2] = pixels[i];
        }
        picture.UnlockBits(data);
    }

    void Paint()
    {
        if (_picture == null || Handle == 0) return;
        try
        {
            using var graphics = Graphics.FromHwnd(Handle);
            graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;     // the picture is larger than we are
            graphics.PixelOffsetMode = PixelOffsetMode.Half;                        // or it leaves a line at the edge
            graphics.DrawImage(_picture, new Rectangle(Point.Empty, Size));
        }
        catch (ExternalException)
        {
            // Windows can refuse while the dialog is being moved or closed. That is one missed picture out of thirty.
        }
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == WmEraseBackground)
        {
            // With a picture there is nothing to erase: black in between would flicker.
            if (_picture == null) FillWithBlack(message.WParam);
            message.Result = 1;
            return;
        }
        base.WndProc(ref message);
        if (message.Msg == WmPaint) Paint();
    }

    void FillWithBlack(nint canvas)
    {
        using var graphics = Graphics.FromHdc(canvas);
        graphics.Clear(Color.Black);
    }

    static Size SizeOf(nint window) => Native.GetClientRect(window, out var area)
        ? new Size(Math.Max(area.Right - area.Left, 1), Math.Max(area.Bottom - area.Top, 1))
        : new Size(1, 1);

    public void Dispose()
    {
        DestroyHandle();
        _picture?.Dispose();
        _picture = null;
    }
}
