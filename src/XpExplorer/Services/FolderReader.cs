using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using XpExplorer.Model;

namespace XpExplorer.Services
{
    /// <summary>
    /// Turns a location into the rows the list shows. Real folders come off the file
    /// system; "My Computer" is assembled from the drives, because it is a virtual
    /// folder with no path of its own.
    /// </summary>
    public static class FolderReader
    {
        /// <summary>The stand-in path for the drive list.</summary>
        public const string MyComputer = "::computer";

        /// <summary>
        /// What to ask the shell for a location's icon. Windows 11 hands out a plain
        /// folder for This PC through every documented call, so the drive list
        /// borrows the resource the shell itself draws.
        /// </summary>
        public static string IconTarget(string location) =>
            IsMyComputer(location) ? "res:imageres.dll,109" : location;

        public static bool IsMyComputer(string location) =>
            string.Equals(location, MyComputer, StringComparison.OrdinalIgnoreCase);

        public static string DisplayName(string location)
        {
            if (string.IsNullOrEmpty(location)) return "";
            if (IsMyComputer(location)) return Lang.T("MyComputer");

            try
            {
                var info = new DirectoryInfo(location);
                // A drive root shows as "Local Disk (C:)" rather than "C:\".
                if (info.Parent == null)
                {
                    var drive = new DriveInfo(location);
                    string label = SafeVolumeLabel(drive);
                    return string.IsNullOrWhiteSpace(label)
                        ? $"{Lang.T("LocalDisk")} ({drive.Name.TrimEnd('\\')})"
                        : $"{label} ({drive.Name.TrimEnd('\\')})";
                }
                return info.Name;
            }
            catch
            {
                return location;
            }
        }

        public static List<ShellEntry> Read(string location, out string error)
        {
            error = null;

            if (IsMyComputer(location)) return Drives();

            var entries = new List<ShellEntry>();

            try
            {
                var folder = new DirectoryInfo(location);

                foreach (var sub in folder.EnumerateDirectories())
                {
                    if (Hidden(sub.Attributes)) continue;
                    entries.Add(new ShellEntry
                    {
                        Name = sub.Name,
                        ParsingName = sub.FullName,
                        Kind = EntryKind.Folder,
                        TypeName = Lang.T("FileFolder"),
                        Modified = SafeTime(() => sub.LastWriteTime)
                    });
                }

                foreach (var file in folder.EnumerateFiles())
                {
                    if (Hidden(file.Attributes)) continue;
                    entries.Add(new ShellEntry
                    {
                        Name = file.Name,
                        ParsingName = file.FullName,
                        Kind = EntryKind.File,
                        TypeName = TypeOf(file.Extension),
                        Size = SafeSize(() => file.Length),
                        Modified = SafeTime(() => file.LastWriteTime)
                    });
                }
            }
            catch (UnauthorizedAccessException)
            {
                error = Lang.T("AccessDenied");
            }
            catch (DirectoryNotFoundException)
            {
                error = Lang.T("NotFound");
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            return entries
                .OrderByDescending(e => e.IsContainer)
                .ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        private static List<ShellEntry> Drives()
        {
            var list = new List<ShellEntry>();

            foreach (var drive in SafeDrives())
            {
                string letter = drive.Name.TrimEnd('\\');
                string label = SafeVolumeLabel(drive);
                string name = string.IsNullOrWhiteSpace(label)
                    ? $"{Lang.T("LocalDisk")} ({letter})"
                    : $"{label} ({letter})";

                var entry = new ShellEntry
                {
                    Name = name,
                    ParsingName = drive.Name,
                    Kind = EntryKind.Drive,
                    TypeName = Lang.T("LocalDisk")
                };

                try
                {
                    if (drive.IsReady)
                    {
                        entry.FreeBytes = drive.AvailableFreeSpace;
                        entry.TotalBytes = drive.TotalSize;
                    }
                }
                catch { }

                list.Add(entry);
            }

            return list;
        }

        private static IEnumerable<DriveInfo> SafeDrives()
        {
            try { return DriveInfo.GetDrives(); }
            catch { return Array.Empty<DriveInfo>(); }
        }

        private static string SafeVolumeLabel(DriveInfo drive)
        {
            try { return drive.IsReady ? drive.VolumeLabel : null; }
            catch { return null; }
        }

        private static bool Hidden(FileAttributes attributes) =>
            attributes.HasFlag(FileAttributes.Hidden) || attributes.HasFlag(FileAttributes.System);

        private static DateTime SafeTime(Func<DateTime> read)
        {
            try { return read(); }
            catch { return default; }
        }

        private static long SafeSize(Func<long> read)
        {
            try { return read(); }
            catch { return 0; }
        }

        /// <summary>The registered description of a file type, e.g. "Textdokument".</summary>
        private static string TypeOf(string extension)
        {
            if (string.IsNullOrEmpty(extension)) return Lang.T("File");

            string described = Interop.ShellIcon.TypeName(extension);
            return string.IsNullOrWhiteSpace(described)
                ? extension.TrimStart('.').ToUpperInvariant() + "-" + Lang.T("File")
                : described;
        }
    }
}
