using System.Windows;
using System.Windows.Interop;

namespace Namaskar.Widget.Interop;

/// <summary>
/// Reparents a WPF window into the hidden "WorkerW" window that Explorer
/// uses to host the desktop wallpaper, so the window renders behind all
/// normal application windows and survives Win+D ("Show Desktop").
///
/// Only suitable for a purely click-through, informational widget: the
/// background WorkerW sits behind SHELLDLL_DefView (the desktop icon
/// view), which spans the whole screen and is above it in z-order, so a
/// window attached here can never receive mouse input regardless of
/// position - confirmed empirically. Do not use this for anything that
/// needs to be clicked.
/// </summary>
public static class DesktopWallpaperHost
{
    public static bool AttachToDesktop(Window window, bool clickThrough)
    {
        ArgumentNullException.ThrowIfNull(window);

        var helper = new WindowInteropHelper(window);
        var hwnd = helper.Handle;
        if (hwnd == IntPtr.Zero)
        {
            throw new InvalidOperationException(
                "Window handle is not yet created. Call AttachToDesktop from the Loaded event.");
        }

        IntPtr workerW = FindWallpaperWorkerW();
        if (workerW == IntPtr.Zero)
        {
            return false;
        }

        IntPtr result = NativeMethods.SetParent(hwnd, workerW);
        if (result == IntPtr.Zero)
        {
            int error = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
            if (error != 0)
            {
                return false;
            }
        }

        SetClickThrough(hwnd, clickThrough);
        return true;
    }

    public static void SetClickThrough(IntPtr hwnd, bool enabled)
    {
        IntPtr exStyle = NativeMethods.GetWindowLongPtrSafe(hwnd, NativeMethods.GWL_EXSTYLE);
        long styleBits = exStyle.ToInt64();

        styleBits |= NativeMethods.WS_EX_TOOLWINDOW;
        styleBits |= NativeMethods.WS_EX_NOACTIVATE;

        if (enabled)
        {
            styleBits |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED;
        }
        else
        {
            styleBits &= ~NativeMethods.WS_EX_TRANSPARENT;
        }

        NativeMethods.SetWindowLongPtrSafe(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(styleBits));
    }

    private static IntPtr FindWallpaperWorkerW()
    {
        IntPtr progman = NativeMethods.FindWindow("Progman", null);
        if (progman == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        NativeMethods.SendMessageTimeout(
            progman,
            NativeMethods.SPAWN_WORKERW,
            IntPtr.Zero,
            IntPtr.Zero,
            NativeMethods.SMTO_NORMAL,
            1000,
            out _);

        IntPtr workerW = IntPtr.Zero;

        NativeMethods.EnumWindows((hWnd, _) =>
        {
            IntPtr shellDefView = NativeMethods.FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellDefView != IntPtr.Zero)
            {
                IntPtr candidate = NativeMethods.FindWindowEx(IntPtr.Zero, hWnd, "WorkerW", null);
                if (candidate != IntPtr.Zero)
                {
                    workerW = candidate;
                }
            }

            return true;
        }, IntPtr.Zero);

        return workerW;
    }
}
