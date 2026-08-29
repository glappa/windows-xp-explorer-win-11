using System;
using System.Runtime.InteropServices;
using XpExplorer.Interop;

namespace XpExplorer.Services
{
    /// <summary>
    /// Turns the shell's own names for folders - "shell:Personal", the class ids in
    /// curly braces - into something this window can show. retro-menu-win11 hands
    /// its places over in exactly that form, so this is what lets the two work
    /// together without either side keeping a table of paths.
    /// </summary>
    public static class ShellNames
    {
        private const string MyComputerClsid = "{20D04FE0-3AEA-1069-A2D8-08002B30309D}";

        /// <summary>True for anything only the shell can make sense of.</summary>
        public static bool IsShellName(string text) =>
            !string.IsNullOrWhiteSpace(text) &&
            (text.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) ||
             text.StartsWith("::", StringComparison.Ordinal) ||
             text.StartsWith("{", StringComparison.Ordinal));

        /// <summary>
        /// The folder behind a shell name, or null when it is one this window cannot
        /// show - the Control Panel, say, which belongs to the real Explorer.
        /// </summary>
        public static string ToLocation(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            name = name.Trim().Trim('"');

            if (FolderReader.IsMyComputer(name)) return name;

            if (name.IndexOf(MyComputerClsid, StringComparison.OrdinalIgnoreCase) >= 0 ||
                string.Equals(name, "shell:MyComputerFolder", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "shell:Drives", StringComparison.OrdinalIgnoreCase))
                return FolderReader.MyComputer;

            try
            {
                var iid = ShellGuids.IShellItem;
                if (NativeMethods.SHCreateItemFromParsingName(name, IntPtr.Zero, ref iid, out object obj) != 0
                    || obj is not IShellItem item)
                    return null;

                try
                {
                    // Only a folder that lives on disk can be listed here; the rest
                    // fail this call, which is exactly the answer we want.
                    item.GetDisplayName(Sigdn.FILESYSPATH, out string path);
                    return string.IsNullOrEmpty(path) ? null : path;
                }
                finally
                {
                    Marshal.ReleaseComObject(item);
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
