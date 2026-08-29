using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace XpExplorer.Interop
{
    /// <summary>
    /// Tells the window when a drive comes or goes. Windows broadcasts that to every
    /// top-level window on its own, so nothing has to be registered for it - the
    /// message only has to be listened for.
    /// </summary>
    internal sealed class DeviceWatcher : IDisposable
    {
        private const int WM_DEVICECHANGE = 0x0219;
        private const int DBT_DEVICEARRIVAL = 0x8000;
        private const int DBT_DEVICEREMOVECOMPLETE = 0x8004;
        private const int DBT_DEVNODES_CHANGED = 0x0007;

        private readonly DispatcherTimer _settle;
        private readonly DispatcherTimer _sweep;
        private string _letters;
        private HwndSource _source;
        private HwndSourceHook _hook;

        /// <summary>Raised once things have settled, not once per message.</summary>
        public event Action Changed;

        public DeviceWatcher(Window window)
        {
            // Plugging a stick in sets off several messages in a row; one answer is
            // enough, and the drive needs a moment before it can be read anyway.
            _settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            _settle.Tick += (_, __) =>
            {
                _settle.Stop();
                _letters = Letters();
                Changed?.Invoke();
            };

            // Not everything announces itself: a share that drops, or a drive made
            // with subst, can disappear in silence. Comparing the drive letters costs
            // one call that touches no disk, so it can be done over and over.
            _letters = Letters();
            _sweep = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            _sweep.Tick += (_, __) =>
            {
                string now = Letters();
                if (now == _letters) return;
                _letters = now;
                Changed?.Invoke();
            };
            _sweep.Start();

            if (window == null) return;

            if (new WindowInteropHelper(window).Handle != IntPtr.Zero) Attach(window);
            else window.SourceInitialized += (_, __) => Attach(window);
        }

        private void Attach(Window window)
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) return;

            _source = HwndSource.FromHwnd(handle);
            if (_source == null) return;

            _hook = OnMessage;
            _source.AddHook(_hook);
        }

        private IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message != WM_DEVICECHANGE) return IntPtr.Zero;

            int what = (int)wParam;
            if (what == DBT_DEVICEARRIVAL || what == DBT_DEVICEREMOVECOMPLETE || what == DBT_DEVNODES_CHANGED)
            {
                _settle.Stop();
                _settle.Start();
            }

            return IntPtr.Zero;
        }

        private static string Letters()
        {
            try { return string.Concat(Directory.GetLogicalDrives()); }
            catch { return ""; }
        }

        public void Dispose()
        {
            _settle.Stop();
            _sweep?.Stop();
            if (_source != null && _hook != null) _source.RemoveHook(_hook);
            _source = null;
            _hook = null;
        }
    }
}
