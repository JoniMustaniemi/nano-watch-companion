using System.Runtime.InteropServices;

namespace NanoWatch.Overlay.Win32;

internal static class NativeMethods
{
    public const int GwlExstyle = -20;
    public const int WsExTransparent = 0x00000020;
    public const int WsExLayered = 0x00080000;
    public const int WsExToolWindow = 0x00000080;
    public const uint WdaExcludeFromCapture = 0x00000011;

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

    /// <summary>Visible on screen, omitted from GDI/screen-capture APIs (Windows 10 2004+).</summary>
    public static void SetExcludeFromScreenCapture(IntPtr hwnd, bool exclude)
    {
        try
        {
            _ = SetWindowDisplayAffinity(hwnd, exclude ? WdaExcludeFromCapture : 0);
        }
        catch (EntryPointNotFoundException)
        {
        }
    }

    public static void SetClickThrough(IntPtr hwnd, bool enabled)
    {
        var stylePtr = GetWindowLong(hwnd, GwlExstyle);
        var style = (int)(Environment.Is64BitProcess ? stylePtr.ToInt64() : stylePtr.ToInt32());
        if (enabled)
        {
            style |= WsExTransparent | WsExLayered | WsExToolWindow;
        }
        else
        {
            style &= ~WsExTransparent;
            style |= WsExLayered | WsExToolWindow;
        }

        SetWindowLong(hwnd, GwlExstyle, new IntPtr(style));
    }

    private static IntPtr GetWindowLong(IntPtr hWnd, int nIndex) =>
        Environment.Is64BitProcess ? GetWindowLongPtr64(hWnd, nIndex) : new IntPtr(GetWindowLong32(hWnd, nIndex));

    private static void SetWindowLong(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
    {
        if (Environment.Is64BitProcess)
        {
            SetWindowLongPtr64(hWnd, nIndex, dwNewLong);
        }
        else
        {
            SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32());
        }
    }
}
