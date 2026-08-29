using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using XpExplorer.Interop;
using XpExplorer.Model;

namespace XpExplorer.Services
{
    /// <summary>
    /// Builds the folder pane: the usual places at the top, the drive list under
    /// them, and below that whatever a folder happens to contain. Windows 11 keeps
    /// its drives in sight the whole time, and this is that, in the old shape.
    /// </summary>
    public static class FolderTree
    {
        /// <summary>Stands in for children that have not been read yet.</summary>
        public static TreeNode Placeholder() => new TreeNode { Name = "…" };

        public static List<TreeNode> Roots()
        {
            var roots = new List<TreeNode>();

            void Add(string name, string path)
            {
                if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return;
                if (roots.Any(r => string.Equals(r.ParsingName, path, StringComparison.OrdinalIgnoreCase)))
                    return;
                roots.Add(Node(name, path));
            }

            Add(Lang.T("Desktop"), Folder(Environment.SpecialFolder.DesktopDirectory));
            Add(Lang.T("MyDocuments"), Folder(Environment.SpecialFolder.MyDocuments));
            Add(Lang.T("MyPictures"), Folder(Environment.SpecialFolder.MyPictures));
            Add(Lang.T("MyMusic"), Folder(Environment.SpecialFolder.MyMusic));
            Add(Lang.T("Downloads"), Downloads());

            var computer = Node(Lang.T("MyComputer"), FolderReader.MyComputer);
            computer.IsDrives = true;
            computer.IsExpanded = true;
            Fill(computer);
            roots.Add(computer);

            return roots;
        }

        /// <summary>Reads a node's children, or puts back the drives for the drive list.</summary>
        public static void Fill(TreeNode node)
        {
            node.Children.Clear();
            node.Filled = true;

            foreach (var child in ChildrenOf(node.ParsingName))
                node.Children.Add(child);
        }

        /// <summary>
        /// Puts new drives in and takes away the ones that have gone, without
        /// throwing away what the pane already has open.
        /// </summary>
        public static bool Resync(TreeNode drives)
        {
            var wanted = ChildrenOf(FolderReader.MyComputer).ToList();
            bool changed = false;

            for (int i = drives.Children.Count - 1; i >= 0; i--)
            {
                var have = drives.Children[i];
                if (wanted.Any(w => Same(w.ParsingName, have.ParsingName))) continue;
                drives.Children.RemoveAt(i);
                changed = true;
            }

            for (int i = 0; i < wanted.Count; i++)
            {
                var want = wanted[i];
                var have = drives.Children.FirstOrDefault(c => Same(c.ParsingName, want.ParsingName));

                if (have == null)
                {
                    drives.Children.Insert(Math.Min(i, drives.Children.Count), want);
                    changed = true;
                    continue;
                }

                // A stick that was plugged in before has a name again now.
                if (have.Name != want.Name)
                {
                    have.Name = want.Name;
                    changed = true;
                }
            }

            return changed;
        }

        private static bool Same(string a, string b) =>
            string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static IEnumerable<TreeNode> ChildrenOf(string location)
        {
            if (string.IsNullOrEmpty(location)) yield break;

            if (FolderReader.IsMyComputer(location))
            {
                foreach (var drive in Drives()) yield return drive;
                yield break;
            }

            DirectoryInfo[] folders;
            try { folders = new DirectoryInfo(location).GetDirectories(); }
            catch { yield break; }

            foreach (var folder in folders.OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                if (folder.Attributes.HasFlag(FileAttributes.Hidden)) continue;
                if (folder.Attributes.HasFlag(FileAttributes.System)) continue;
                yield return Node(folder.Name, folder.FullName);
            }
        }

        private static IEnumerable<TreeNode> Drives()
        {
            DriveInfo[] drives;
            try { drives = DriveInfo.GetDrives(); }
            catch { yield break; }

            foreach (var drive in drives)
            {
                string name;
                try { name = FolderReader.DisplayName(drive.Name); }
                catch { name = drive.Name; }

                yield return Node(name, drive.Name);
            }
        }

        private static TreeNode Node(string name, string path)
        {
            var node = new TreeNode
            {
                Name = name,
                ParsingName = path,
                Icon = ShellIcon.Get(FolderReader.IconTarget(path), 16)
            };

            // Something to click on; the real children arrive when it is opened.
            node.Children.Add(Placeholder());
            return node;
        }

        private static string Folder(Environment.SpecialFolder folder)
        {
            try { return Environment.GetFolderPath(folder); }
            catch { return null; }
        }

        private static string Downloads()
        {
            try
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            }
            catch
            {
                return null;
            }
        }
    }
}
