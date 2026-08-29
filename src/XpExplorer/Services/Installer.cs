using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Microsoft.Win32;

namespace XpExplorer.Services
{
    public sealed class InstallOptions
    {
        public bool StartMenuShortcut = true;
        public bool DesktopShortcut;
        public bool TakeWinE;
    }

    /// <summary>
    /// Puts the program into the user's own program folder - no administrator and
    /// nothing written outside this account. What is laid down there is a plain
    /// folder of files rather than one packed executable, because a packed one has
    /// to unpack itself on every start and that is time nobody gets back.
    ///
    /// The setup carries that folder inside itself as "payload.zip". A copy without
    /// one - the portable download, or a build straight from the sources - falls
    /// back to copying the single file it is.
    /// </summary>
    public static class Installer
    {
        private const string UninstallKey =
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall\XpExplorerWin11";

        private const string PayloadResource = "payload.zip";

        public static string InstallDirectory => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "XpExplorer");

        public static string InstalledExecutable => Path.Combine(InstallDirectory, "XpExplorer.exe");

        public static bool IsInstalled => File.Exists(InstalledExecutable);

        public static string CurrentExecutable => Environment.ProcessPath;

        public static bool RunningFromInstallDirectory =>
            string.Equals(Path.GetDirectoryName(CurrentExecutable ?? ""), InstallDirectory,
                StringComparison.OrdinalIgnoreCase);

        /// <summary>True for the setup download, false for the portable one.</summary>
        public static bool HasPayload => PayloadName() != null;

        private static string StartMenuShortcutPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs", "XP Explorer.lnk");

        private static string DesktopShortcutPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            "XP Explorer.lnk");

        public static void Install(InstallOptions options, Action<string> log)
        {
            log($"Ziel: {InstallDirectory}");
            Directory.CreateDirectory(InstallDirectory);

            StopRunningCopies(log);

            if (HasPayload) Unpack(log);
            else CopySelf(log);

            if (options.StartMenuShortcut)
            {
                CreateShortcut(StartMenuShortcutPath, InstalledExecutable, "Dateifenster im XP-Stil");
                log("Verknüpfung im Startmenü angelegt.");
            }

            if (options.DesktopShortcut)
            {
                CreateShortcut(DesktopShortcutPath, InstalledExecutable, "Dateifenster im XP-Stil");
                log("Verknüpfung auf dem Desktop angelegt.");
            }

            if (options.TakeWinE)
            {
                // Set from the installed copy, so the entry points at the file that
                // is going to stay put.
                Run(InstalledExecutable, "--win-e=on", wait: true);
                log("Windows+E öffnet künftig dieses Fenster.");
            }

            WriteUninstallEntry();
            log("In der Programmliste von Windows eingetragen.");
        }

        public static void Uninstall(Action<string> log)
        {
            StopRunningCopies(log);

            if (WinEKey.IsSet)
            {
                WinEKey.Clear(out _);
                log("Windows+E gehört wieder Windows.");
            }

            foreach (var shortcut in new[] { StartMenuShortcutPath, DesktopShortcutPath })
            {
                try
                {
                    if (File.Exists(shortcut)) { File.Delete(shortcut); log("Verknüpfung entfernt."); }
                }
                catch { }
            }

            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); }
            catch { }

            log("Einstellungen bleiben erhalten in " + AppSettings.Folder);

            ScheduleFolderRemoval(InstallDirectory);
        }

        // ---------------------------------------------------------------- putting files down

        private static string PayloadName() =>
            Assembly.GetEntryAssembly()?.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith(PayloadResource, StringComparison.OrdinalIgnoreCase));

        private static void Unpack(Action<string> log)
        {
            string name = PayloadName();
            using var packed = Assembly.GetEntryAssembly()?.GetManifestResourceStream(name);
            if (packed == null) { CopySelf(log); return; }

            using var archive = new ZipArchive(packed, ZipArchiveMode.Read);
            int written = 0;

            foreach (var entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name)) continue;   // a folder

                string target = Path.GetFullPath(Path.Combine(InstallDirectory, entry.FullName));

                // Nothing from the archive may land outside the install folder.
                if (!target.StartsWith(InstallDirectory, StringComparison.OrdinalIgnoreCase)) continue;

                Directory.CreateDirectory(Path.GetDirectoryName(target));
                entry.ExtractToFile(target, overwrite: true);
                written++;
            }

            log($"{written} Dateien ausgepackt.");
        }

        private static void CopySelf(Action<string> log)
        {
            string source = CurrentExecutable;
            if (string.IsNullOrEmpty(source)) return;
            if (string.Equals(source, InstalledExecutable, StringComparison.OrdinalIgnoreCase)) return;

            File.Copy(source, InstalledExecutable, true);
            log("Programmdatei kopiert.");
        }

        private static void StopRunningCopies(Action<string> log)
        {
            try
            {
                bool any = false;

                foreach (var process in Process.GetProcessesByName("XpExplorer"))
                {
                    if (process.Id == Environment.ProcessId) continue;

                    try
                    {
                        process.CloseMainWindow();
                        if (!process.WaitForExit(3000)) process.Kill();
                        any = true;
                    }
                    catch { }
                }

                if (any) log("Laufende Fenster geschlossen.");
            }
            catch { }
        }

        // ---------------------------------------------------------------- registry and shortcuts

        private static void WriteUninstallEntry()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(UninstallKey);
                if (key == null) return;

                string version = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "0.1.0";

                key.SetValue("DisplayName", "XP Explorer");
                key.SetValue("DisplayVersion", version);
                key.SetValue("Publisher", "glappa");
                key.SetValue("DisplayIcon", InstalledExecutable);
                key.SetValue("InstallLocation", InstallDirectory);
                key.SetValue("UninstallString", "\"" + InstalledExecutable + "\" --uninstall");
                key.SetValue("URLInfoAbout", "https://github.com/glappa/windows-xp-explorer-win-11");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);

                try
                {
                    long size = new DirectoryInfo(InstallDirectory)
                        .EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
                    key.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord);
                }
                catch { }
            }
            catch { }
        }

        /// <summary>Uses the scripting host that ships with Windows rather than COM by hand.</summary>
        public static void CreateShortcut(string linkPath, string target, string description)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(linkPath));

                var type = Type.GetTypeFromProgID("WScript.Shell");
                if (type == null) return;

                dynamic shell = Activator.CreateInstance(type);
                dynamic link = shell.CreateShortcut(linkPath);
                link.TargetPath = target;
                link.WorkingDirectory = Path.GetDirectoryName(target);
                link.Description = description;
                link.IconLocation = target + ",0";
                link.Save();
            }
            catch { }
        }

        private static void Run(string file, string arguments, bool wait)
        {
            try
            {
                var process = Process.Start(new ProcessStartInfo(file, arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });

                if (wait) process?.WaitForExit(6000);
            }
            catch { }
        }

        /// <summary>The folder cannot delete itself while we are running out of it.</summary>
        private static void ScheduleFolderRemoval(string folder)
        {
            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe",
                    $"/c timeout /t 3 /nobreak >nul & rd /s /q \"{folder}\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
            catch { }
        }
    }
}
