using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using XpExplorer.Model;

namespace XpExplorer.Services
{
    /// <summary>
    /// The search behind the "Suchen" panel: walks a folder and everything under it,
    /// handing back hits as they turn up rather than at the end, and stops the moment
    /// it is told to. Nothing is indexed and nothing is cached - the same way the
    /// search in the file window of the day worked.
    /// </summary>
    public static class FolderSearch
    {
        /// <summary>Files larger than this are not read when looking for a phrase.</summary>
        private const long ContentSizeLimit = 16L * 1024 * 1024;

        /// <summary>A search this long has gone wrong; better to stop than to crawl on.</summary>
        public const int ResultLimit = 10000;

        /// <summary>Hits are handed over in bundles, so the list is not redrawn per file.</summary>
        private const int BatchSize = 40;
        private static readonly TimeSpan BatchDelay = TimeSpan.FromMilliseconds(250);

        public sealed class Query
        {
            /// <summary>Where to start. The drive list searches every ready drive.</summary>
            public string Root { get; set; }

            /// <summary>Part of a name, or a pattern with * and ?. Empty means everything.</summary>
            public string Name { get; set; }

            /// <summary>A word or a phrase inside the file. Empty skips reading them.</summary>
            public string Contains { get; set; }

            public bool IncludeSubfolders { get; set; } = true;
        }

        public sealed class Report
        {
            public List<ShellEntry> Found { get; set; } = new List<ShellEntry>();

            /// <summary>The folder being looked through right now, for the status bar.</summary>
            public string Looking { get; set; }

            public int Total { get; set; }

            /// <summary>Set when the search stopped because it had found enough.</summary>
            public bool HitLimit { get; set; }
        }

        public static Task RunAsync(Query query, IProgress<Report> progress, CancellationToken cancel) =>
            Task.Run(() => Run(query, progress, cancel), cancel);

        private static void Run(Query query, IProgress<Report> progress, CancellationToken cancel)
        {
            var match = NameMatcher(query.Name);
            string phrase = string.IsNullOrEmpty(query.Contains) ? null : query.Contains;

            var batch = new List<ShellEntry>();
            var since = DateTime.UtcNow;
            int total = 0;
            string looking = null;

            void Flush(bool force)
            {
                if (!force && batch.Count < BatchSize && DateTime.UtcNow - since < BatchDelay) return;
                if (batch.Count == 0 && !force) return;

                progress.Report(new Report
                {
                    Found = new List<ShellEntry>(batch),
                    Looking = looking,
                    Total = total
                });

                batch.Clear();
                since = DateTime.UtcNow;
            }

            var pending = new Stack<string>();
            foreach (string start in Roots(query.Root)) pending.Push(start);

            while (pending.Count > 0)
            {
                if (cancel.IsCancellationRequested) break;

                string folder = pending.Pop();
                looking = folder;

                DirectoryInfo[] children = null;
                FileInfo[] files = null;

                try
                {
                    var here = new DirectoryInfo(folder);
                    children = here.GetDirectories();
                    files = here.GetFiles();
                }
                catch
                {
                    // Locked, gone, or not ours to read. Skip it and carry on.
                    continue;
                }

                foreach (var file in files)
                {
                    if (cancel.IsCancellationRequested) break;
                    if (Hidden(file.Attributes)) continue;
                    if (!match(file.Name)) continue;
                    if (phrase != null && !Contains(file, phrase, cancel)) continue;

                    batch.Add(new ShellEntry
                    {
                        Name = file.Name,
                        ParsingName = file.FullName,
                        Kind = EntryKind.File,
                        TypeName = FolderReader.TypeOf(file.Extension),
                        Location = file.DirectoryName,
                        Size = Safe(() => file.Length),
                        Modified = SafeTime(() => file.LastWriteTime)
                    });

                    total++;
                    Flush(false);
                    if (total >= ResultLimit) break;
                }

                // A folder whose name matches is a hit in its own right, unless the
                // search is for something written inside a file.
                foreach (var child in children)
                {
                    if (cancel.IsCancellationRequested) break;
                    if (Hidden(child.Attributes)) continue;

                    if (phrase == null && match(child.Name))
                    {
                        batch.Add(new ShellEntry
                        {
                            Name = child.Name,
                            ParsingName = child.FullName,
                            Kind = EntryKind.Folder,
                            TypeName = Lang.T("FileFolder"),
                            Location = child.Parent?.FullName,
                            Modified = SafeTime(() => child.LastWriteTime)
                        });

                        total++;
                        Flush(false);
                    }

                    // Junctions and symbolic links lead in circles.
                    if (query.IncludeSubfolders && !child.Attributes.HasFlag(FileAttributes.ReparsePoint))
                        pending.Push(child.FullName);
                }

                if (total >= ResultLimit) break;
                Flush(false);
            }

            progress.Report(new Report
            {
                Found = new List<ShellEntry>(batch),
                Looking = null,
                Total = total,
                HitLimit = total >= ResultLimit
            });
        }

        /// <summary>The drive list searches every drive that answers.</summary>
        private static IEnumerable<string> Roots(string root)
        {
            if (!FolderReader.IsMyComputer(root))
            {
                if (!string.IsNullOrWhiteSpace(root)) yield return root;
                yield break;
            }

            DriveInfo[] drives;
            try { drives = DriveInfo.GetDrives(); }
            catch { yield break; }

            foreach (var drive in drives)
            {
                bool ready;
                try { ready = drive.IsReady && drive.DriveType != DriveType.CDRom; }
                catch { ready = false; }
                if (ready) yield return drive.RootDirectory.FullName;
            }
        }

        /// <summary>
        /// Plain text matches anywhere in the name; * and ? turn it into a pattern,
        /// which is what anyone who typed "*.txt" into that box expects.
        /// </summary>
        private static Func<string, bool> NameMatcher(string wanted)
        {
            if (string.IsNullOrWhiteSpace(wanted)) return _ => true;
            wanted = wanted.Trim();

            if (wanted.IndexOf('*') < 0 && wanted.IndexOf('?') < 0)
                return name => name.IndexOf(wanted, StringComparison.CurrentCultureIgnoreCase) >= 0;

            string pattern = "^" + Regex.Escape(wanted).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return name => regex.IsMatch(name);
        }

        /// <summary>
        /// Looks for a phrase inside a file. Read as text, which finds it in anything
        /// written as text and quietly fails on anything that is not.
        /// </summary>
        private static bool Contains(FileInfo file, string phrase, CancellationToken cancel)
        {
            try
            {
                if (file.Length > ContentSizeLimit || file.Length == 0) return false;

                using var reader = new StreamReader(file.FullName, Encoding.UTF8, true);

                // Lines are read one at a time, with the previous one kept, so a
                // phrase that straddles a line break is still found.
                string previous = "";
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (cancel.IsCancellationRequested) return false;

                    if (line.IndexOf(phrase, StringComparison.CurrentCultureIgnoreCase) >= 0) return true;
                    if ((previous + " " + line).IndexOf(phrase, StringComparison.CurrentCultureIgnoreCase) >= 0)
                        return true;

                    previous = line.Length > 400 ? line.Substring(line.Length - 400) : line;
                }
            }
            catch
            {
                // In use, unreadable, or not text at all.
            }

            return false;
        }

        private static bool Hidden(FileAttributes attributes) =>
            attributes.HasFlag(FileAttributes.Hidden) || attributes.HasFlag(FileAttributes.System);

        private static long Safe(Func<long> read)
        {
            try { return read(); } catch { return 0; }
        }

        private static DateTime SafeTime(Func<DateTime> read)
        {
            try { return read(); } catch { return default; }
        }
    }
}
