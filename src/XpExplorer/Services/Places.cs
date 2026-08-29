using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using XpExplorer.Model;

namespace XpExplorer.Services
{
    /// <summary>
    /// The entries in the "Other Places" card, and the first location a new window
    /// opens at.
    /// </summary>
    public static class Places
    {
        public static string Home =>
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) is { Length: > 0 } documents
            && Directory.Exists(documents)
                ? documents
                : FolderReader.MyComputer;

        /// <summary>
        /// XP put the parent folder first, then the standard places. Whatever the
        /// window is already showing is left out, since going there does nothing.
        /// </summary>
        public static List<ShellEntry> Other(string current)
        {
            var list = new List<ShellEntry>();

            void Add(string name, string path, EntryKind kind = EntryKind.Folder)
            {
                if (string.IsNullOrWhiteSpace(path)) return;
                if (string.Equals(path, current, StringComparison.OrdinalIgnoreCase)) return;
                if (kind != EntryKind.Place && !FolderReader.IsMyComputer(path) && !Directory.Exists(path)) return;
                if (list.Any(e => string.Equals(e.ParsingName, path, StringComparison.OrdinalIgnoreCase))) return;

                list.Add(new ShellEntry
                {
                    Name = name,
                    ParsingName = path,
                    Kind = kind,
                    TypeName = FolderReader.IsMyComputer(path) ? Lang.T("SystemFolder") : Lang.T("FileFolder")
                });
            }

            string parent = Navigator.Parent(current);
            if (parent != null)
                Add(FolderReader.DisplayName(parent), parent);

            Add(Lang.T("Desktop"), Folder(Environment.SpecialFolder.DesktopDirectory));
            Add(Lang.T("MyDocuments"), Folder(Environment.SpecialFolder.MyDocuments));
            Add(Lang.T("MyPictures"), Folder(Environment.SpecialFolder.MyPictures));
            Add(Lang.T("MyMusic"), Folder(Environment.SpecialFolder.MyMusic));
            Add(Lang.T("MyComputer"), FolderReader.MyComputer, EntryKind.Drive);

            return list;
        }

        private static string Folder(Environment.SpecialFolder folder)
        {
            try { return Environment.GetFolderPath(folder); }
            catch { return null; }
        }
    }
}
