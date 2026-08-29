using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace XpExplorer.Services
{
    /// <summary>
    /// Windows+E, and the folder button on the taskbar, go through one verb in the
    /// registry: "opennewwindow" on the class that stands for the file explorer.
    /// Writing that verb under HKEY_CURRENT_USER puts this window there instead,
    /// for this account only and without touching anything Windows ships.
    ///
    /// Nothing here runs on its own - it happens when the switch in the Extras menu
    /// is set, and taking it out again removes the entry and gives Windows its own
    /// window back.
    /// </summary>
    public static class WinEKey
    {
        private const string Branch =
            @"Software\Classes\CLSID\{52205fd8-5dfb-447d-801a-d0b52f2e83e1}\shell\opennewwindow";

        private const string CommandBranch = Branch + @"\command";

        /// <summary>Windows+E has always opened the drive list, so that is where it lands.</summary>
        private const string StartAt = "shell:MyComputerFolder";

        public static string OwnExecutable => Process.GetCurrentProcess().MainModule?.FileName;

        /// <summary>True while Windows+E is set to open this window.</summary>
        public static bool IsSet
        {
            get
            {
                string command = Registered();
                return command != null &&
                       command.IndexOf("XpExplorer.exe", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        /// <summary>What the entry currently says, or null when there is none.</summary>
        public static string Registered()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(CommandBranch);
                return key?.GetValue(null) as string;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Points Windows+E at this window. Overwrites an older entry of ours.</summary>
        public static bool Set(out string error)
        {
            error = null;
            string exe = OwnExecutable;

            if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
            {
                error = Lang.T("WinEKeyNoPath");
                return false;
            }

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(CommandBranch);
                key.SetValue(null, $"\"{exe}\" {StartAt}");

                // Without this Windows keeps handing the job to its own component and
                // the line above is never read.
                key.SetValue("DelegateExecute", "");
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Takes the entry out again, which hands Windows+E back to Windows.</summary>
        public static bool Clear(out string error)
        {
            error = null;

            try
            {
                using var parent = Registry.CurrentUser.OpenSubKey(
                    @"Software\Classes\CLSID\{52205fd8-5dfb-447d-801a-d0b52f2e83e1}\shell", writable: true);

                // Only what we put there goes; anything else under the class stays.
                if (parent?.OpenSubKey("opennewwindow") != null)
                    parent.DeleteSubKeyTree("opennewwindow");

                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Puts a stale entry right. Moving or rebuilding the program would otherwise
        /// leave Windows+E pointing at a file that is no longer there, and then it
        /// would do nothing at all.
        /// </summary>
        public static void Repair()
        {
            try
            {
                string command = Registered();
                if (command == null) return;
                if (command.IndexOf("XpExplorer.exe", StringComparison.OrdinalIgnoreCase) < 0) return;

                string path = command.StartsWith("\"", StringComparison.Ordinal)
                    ? command.Substring(1, Math.Max(0, command.IndexOf('"', 1) - 1))
                    : command.Split(' ')[0];

                if (File.Exists(path)) return;

                Set(out _);
            }
            catch
            {
                // A registry that will not answer is not worth a message box at startup.
            }
        }
    }
}
