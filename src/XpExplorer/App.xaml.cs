using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using XpExplorer.Services;
using XpExplorer.Views;

namespace XpExplorer
{
    public partial class App : Application
    {
        public static App Me => (App)Current;

        public RetroBarBridge RetroBar { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += (_, args) =>
            {
                MessageBox.Show(args.Exception.ToString(), "XP Explorer",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };

            AppSettings.Load();

            // --win-e=on and --win-e=off do the same as the switch in the Extras menu
            // and then stop, so an installer or a script can set it without a window.
            string winE = e.Args.FirstOrDefault(
                a => a.StartsWith("--win-e=", StringComparison.OrdinalIgnoreCase));
            if (winE != null)
            {
                SwitchWinEKey(winE.Substring("--win-e=".Length));
                Shutdown();
                return;
            }

            RetroBar = new RetroBarBridge();
            RetroBar.Changed += OnRetroBarChanged;
            RetroBar.Watch();

            // Moving or rebuilding the program would leave a Windows+E entry
            // pointing at a file that is gone.
            WinEKey.Repair();

            Lang.Apply(AppSettings.Instance.Language, RetroBar.Language);
            ThemeManager.Apply(ActiveThemeName());

            // Paths on the command line open as tabs, which is what makes this
            // usable as the folder handler for retro-menu-win11. That one hands its
            // places over as shell names, so those are understood as well.
            var wanted = e.Args.Where(a => !a.StartsWith("-", StringComparison.Ordinal)).ToList();
            var locations = new List<string>();
            bool handedOver = false;

            foreach (string argument in wanted)
            {
                string resolved = ShellNames.IsShellName(argument)
                    ? ShellNames.ToLocation(argument)
                    : Resolve(argument);

                if (resolved == null)
                {
                    // A place with no folder behind it - the Control Panel, say.
                    // Better the real Explorer shows it than nothing at all.
                    HandOver(argument);
                    handedOver = true;
                    continue;
                }

                locations.Add(resolved);
            }

            if (locations.Count == 0 && handedOver)
            {
                Shutdown();
                return;
            }

            var window = new ExplorerWindow(locations.ToArray());
            window.Show();
        }

        private static string Resolve(string argument)
        {
            if (string.IsNullOrWhiteSpace(argument)) return Places.Home;

            try
            {
                string expanded = Environment.ExpandEnvironmentVariables(argument.Trim().Trim('"'));
                if (Directory.Exists(expanded)) return Path.GetFullPath(expanded);
                if (File.Exists(expanded)) return Path.GetDirectoryName(Path.GetFullPath(expanded));
            }
            catch { }

            return Navigator.Resolve(argument) ?? Places.Home;
        }

        /// <summary>
        /// Sets or clears the Windows+E entry from the command line, and says on the
        /// console what happened, since there is no window to say it in.
        /// </summary>
        private static void SwitchWinEKey(string wanted)
        {
            bool on = wanted.Equals("on", StringComparison.OrdinalIgnoreCase)
                      || wanted == "1"
                      || wanted.Equals("true", StringComparison.OrdinalIgnoreCase);

            bool done = on ? WinEKey.Set(out string error) : WinEKey.Clear(out error);

            if (!done)
                MessageBox.Show(Lang.Format("WinEKeyFailed", error), "XP Explorer",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        /// <summary>Passes a place we cannot show on to the Windows Explorer.</summary>
        private static void HandOver(string argument)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = argument,
                    UseShellExecute = true
                });
            }
            catch { }
        }

        public static string ActiveThemeName()
        {
            var settings = AppSettings.Instance;
            if (settings.FollowRetroBarTheme && Me?.RetroBar != null && Me.RetroBar.IsPresent)
                return ThemeManager.MapFromRetroBar(Me.RetroBar.Theme);
            return settings.Theme;
        }

        private void OnRetroBarChanged()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (AppSettings.Instance.FollowRetroBarTheme)
                    ThemeManager.Apply(ActiveThemeName());

                if (AppSettings.Instance.Language == "auto")
                {
                    Lang.Apply("auto", RetroBar.Language);
                    foreach (var window in Windows.OfType<ExplorerWindow>()) window.Relabel();
                }
            }));
        }

        protected override void OnExit(ExitEventArgs e)
        {
            RetroBar?.Dispose();
            base.OnExit(e);
        }
    }
}
