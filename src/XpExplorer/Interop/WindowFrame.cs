using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace XpExplorer.Interop
{
    /// <summary>
    /// Gives a window without a frame of its own the two things Windows normally
    /// provides: edges that can be dragged to resize, and a maximised size that
    /// stops at the taskbar instead of covering it.
    /// </summary>
    internal static class WindowFrame
    {
        private const int WM_NCHITTEST = 0x0084;
        private const int WM_GETMINMAXINFO = 0x0024;

        private const int HTCLIENT = 1;
        private const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13,
                          HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

        /// <summary>How wide the invisible grab band along each edge is, in points.</summary>
        private const double Grab = 6;

        /// <summary>The corners take a wider band, the way every window does.</summary>
        private const double Corner = 14;

        public static void Attach(Window window)
        {
            if (window == null) return;

            if (window.IsLoaded || new WindowInteropHelper(window).Handle != IntPtr.Zero) Hook(window);
            else window.SourceInitialized += (_, __) => Hook(window);
        }

        private static void Hook(Window window)
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) return;

            HwndSource.FromHwnd(handle)?.AddHook((IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled) =>
            {
                switch (message)
                {
                    case WM_NCHITTEST:
                        int code = HitTest(window, hwnd, lParam);
                        if (code == HTCLIENT) return IntPtr.Zero;
                        handled = true;
                        return new IntPtr(code);

                    case WM_GETMINMAXINFO:
                        FitToWorkArea(hwnd, lParam);
                        return IntPtr.Zero;
                }

                return IntPtr.Zero;
            });
        }

        private static int HitTest(Window window, IntPtr hwnd, IntPtr lParam)
        {
            if (window.ResizeMode == ResizeMode.NoResize || window.ResizeMode == ResizeMode.CanMinimize)
                return HTCLIENT;
            if (window.WindowState != WindowState.Normal) return HTCLIENT;
            if (!GetWindowRect(hwnd, out RECT frame)) return HTCLIENT;

            // The cursor comes in device pixels, so the bands have to be measured
            // in those as well or they shrink on a scaled display.
            double scale = Dpi(hwnd) / 96.0;
            double grab = Grab * scale;
            double corner = Corner * scale;

            int x = unchecked((short)(long)lParam);
            int y = unchecked((short)((long)lParam >> 16));

            double fromLeft = x - frame.Left;
            double fromRight = frame.Right - x;
            double fromTop = y - frame.Top;
            double fromBottom = frame.Bottom - y;

            if (fromLeft < 0 || fromRight < 0 || fromTop < 0 || fromBottom < 0) return HTCLIENT;

            bool left = fromLeft <= grab, right = fromRight <= grab;
            bool top = fromTop <= grab, bottom = fromBottom <= grab;

            if (top && fromLeft <= corner) return HTTOPLEFT;
            if (top && fromRight <= corner) return HTTOPRIGHT;
            if (bottom && fromLeft <= corner) return HTBOTTOMLEFT;
            if (bottom && fromRight <= corner) return HTBOTTOMRIGHT;
            if (left && fromTop <= corner) return HTTOPLEFT;
            if (right && fromTop <= corner) return HTTOPRIGHT;
            if (left && fromBottom <= corner) return HTBOTTOMLEFT;
            if (right && fromBottom <= corner) return HTBOTTOMRIGHT;

            if (left) return HTLEFT;
            if (right) return HTRIGHT;
            if (top) return HTTOP;
            if (bottom) return HTBOTTOM;

            // The grip in the corner of the status bar, a little larger than the edge.
            if (fromRight <= corner && fromBottom <= corner) return HTBOTTOMRIGHT;

            return HTCLIENT;
        }

        /// <summary>
        /// A window without a caption maximises over the taskbar unless it is told
        /// where the usable part of the screen ends.
        /// </summary>
        private static void FitToWorkArea(IntPtr hwnd, IntPtr lParam)
        {
            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero) return;

            var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (!GetMonitorInfo(monitor, ref info)) return;

            var minMax = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            minMax.ptMaxPosition.X = info.rcWork.Left - info.rcMonitor.Left;
            minMax.ptMaxPosition.Y = info.rcWork.Top - info.rcMonitor.Top;
            minMax.ptMaxSize.X = info.rcWork.Right - info.rcWork.Left;
            minMax.ptMaxSize.Y = info.rcWork.Bottom - info.rcWork.Top;
            Marshal.StructureToPtr(minMax, lParam, true);
        }

        private static double Dpi(IntPtr hwnd)
        {
            try
            {
                uint dpi = NativeMethods.GetDpiForWindow(hwnd);
                return dpi == 0 ? 96 : dpi;
            }
            catch
            {
                return 96;
            }
        }

        // ---------------------------------------------------------------- interop

        private const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
    }
}
