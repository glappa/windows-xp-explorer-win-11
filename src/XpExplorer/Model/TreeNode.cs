using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Media.Imaging;

namespace XpExplorer.Model
{
    /// <summary>
    /// One line in the folder pane. Children are only read when a node is opened,
    /// so putting the pane up costs a handful of directory reads and not a walk of
    /// the whole disk.
    /// </summary>
    public sealed class TreeNode : INotifyPropertyChanged
    {
        private bool _expanded;
        private bool _selected;
        private BitmapSource _icon;

        public string Name { get; set; }

        /// <summary>A path, or the stand-in for the drive list.</summary>
        public string ParsingName { get; set; }

        /// <summary>The drive list, which is rebuilt when a stick is plugged in.</summary>
        public bool IsDrives { get; set; }

        public ObservableCollection<TreeNode> Children { get; } = new ObservableCollection<TreeNode>();

        /// <summary>Set once the real children have been read in place of the stand-in.</summary>
        public bool Filled { get; set; }

        public BitmapSource Icon
        {
            get => _icon;
            set { _icon = value; Changed(nameof(Icon)); }
        }

        public bool IsExpanded
        {
            get => _expanded;
            set { _expanded = value; Changed(nameof(IsExpanded)); }
        }

        public bool IsSelected
        {
            get => _selected;
            set { _selected = value; Changed(nameof(IsSelected)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void Changed(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
