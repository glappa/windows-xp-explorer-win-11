using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;
using System.Windows.Media.Imaging;
using XpExplorer.Services;

namespace XpExplorer.Model
{
    /// <summary>
    /// One card in the tab strip. Every tab keeps its own trail, its own listing and
    /// its own selection, so switching back and forth lands exactly where you left.
    /// </summary>
    public sealed class FolderTab : INotifyPropertyChanged
    {
        private string _title = "";
        private BitmapSource _icon;
        private bool _isActive;

        public Navigator Nav { get; } = new Navigator();

        public List<ShellEntry> Entries { get; set; } = new List<ShellEntry>();

        /// <summary>What was selected here, by parsing name, to put back on return.</summary>
        public List<string> Selection { get; set; } = new List<string>();

        /// <summary>Why the folder is empty, when it is not simply empty.</summary>
        public string Error { get; set; }

        // ---- the search panel, which every tab keeps for itself

        /// <summary>The task pane is showing the search panel rather than the tasks.</summary>
        public bool Searching { get; set; }

        /// <summary>Hits so far. Filled while the search runs, so the list grows live.</summary>
        public ObservableCollection<ShellEntry> Results { get; set; }

        /// <summary>What was typed, kept so it is still there on the way back.</summary>
        public string NameQuery { get; set; } = "";
        public string TextQuery { get; set; } = "";
        public string Scope { get; set; }

        /// <summary>Set while a search is running, and used to call it off.</summary>
        public CancellationTokenSource Cancel { get; set; }

        public bool IsRunning => Cancel != null && !Cancel.IsCancellationRequested;

        /// <summary>True once a search has been started here, for the empty note.</summary>
        public bool Searched { get; set; }

        /// <summary>What the status bar says while searching.</summary>
        public string SearchStatus { get; set; } = "";

        public string Title
        {
            get => _title;
            set { _title = value; Changed(nameof(Title)); }
        }

        public BitmapSource Icon
        {
            get => _icon;
            set { _icon = value; Changed(nameof(Icon)); }
        }

        public bool IsActive
        {
            get => _isActive;
            set { _isActive = value; Changed(nameof(IsActive)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void Changed(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
