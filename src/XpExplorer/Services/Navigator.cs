using System;
using System.Collections.Generic;
using System.IO;

namespace XpExplorer.Services
{
    /// <summary>
    /// Where the window is, where it has been and where it can go back to. The
    /// history behaves like the toolbar buttons expect: going somewhere new after
    /// stepping back throws the forward trail away.
    /// </summary>
    public sealed class Navigator
    {
        private readonly List<string> _history = new List<string>();
        private int _at = -1;

        public string Current => _at >= 0 && _at < _history.Count ? _history[_at] : null;

        public bool CanGoBack => _at > 0;
        public bool CanGoForward => _at >= 0 && _at < _history.Count - 1;
        public bool CanGoUp => Parent(Current) != null;

        public event Action Changed;

        public void Go(string location)
        {
            if (string.IsNullOrWhiteSpace(location)) return;
            if (string.Equals(location, Current, StringComparison.OrdinalIgnoreCase)) return;

            if (_at < _history.Count - 1)
                _history.RemoveRange(_at + 1, _history.Count - _at - 1);

            _history.Add(location);
            _at = _history.Count - 1;

            // A very long trail is of no use to anyone.
            if (_history.Count > 60)
            {
                _history.RemoveRange(0, _history.Count - 40);
                _at = _history.Count - 1;
            }

            Changed?.Invoke();
        }

        public void Back()
        {
            if (!CanGoBack) return;
            _at--;
            Changed?.Invoke();
        }

        public void Forward()
        {
            if (!CanGoForward) return;
            _at++;
            Changed?.Invoke();
        }

        public void Up()
        {
            string parent = Parent(Current);
            if (parent != null) Go(parent);
        }

        /// <summary>
        /// One level up. A drive root leads to the drive list rather than nowhere,
        /// which is how Explorer has always behaved.
        /// </summary>
        public static string Parent(string location)
        {
            if (string.IsNullOrEmpty(location)) return null;
            if (FolderReader.IsMyComputer(location)) return null;

            try
            {
                var folder = new DirectoryInfo(location);
                if (folder.Parent != null) return folder.Parent.FullName;
                return FolderReader.MyComputer;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Turns whatever the address bar holds into something to navigate to.</summary>
        public static string Resolve(string typed)
        {
            if (string.IsNullOrWhiteSpace(typed)) return null;
            typed = typed.Trim().Trim('"');

            if (FolderReader.IsMyComputer(typed)) return typed;
            if (string.Equals(typed, Lang.T("MyComputer"), StringComparison.CurrentCultureIgnoreCase))
                return FolderReader.MyComputer;

            try
            {
                string expanded = Environment.ExpandEnvironmentVariables(typed);
                if (Directory.Exists(expanded)) return Path.GetFullPath(expanded);
            }
            catch { }

            return null;
        }
    }
}
