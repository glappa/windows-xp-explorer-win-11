using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Media.Imaging;
using XpExplorer.Interop;

namespace XpExplorer.Model
{
    public enum EntryKind
    {
        Folder,
        File,
        Drive,
        Place
    }

    /// <summary>One row in the file list: a folder, a file, a drive or a shell place.</summary>
    public sealed class ShellEntry : INotifyPropertyChanged
    {
        private BitmapSource _icon;
        private BitmapSource _largeIcon;
        private bool _iconRequested;
        private bool _largeRequested;

        public string Name { get; set; }

        /// <summary>What the shell can parse: a path, or something like shell:MyComputerFolder.</summary>
        public string ParsingName { get; set; }

        public EntryKind Kind { get; set; }

        public long Size { get; set; }
        public DateTime Modified { get; set; }

        /// <summary>"Dateiordner", "Textdokument", "Lokaler Datenträger" …</summary>
        public string TypeName { get; set; }

        /// <summary>Which folder a search hit came out of. Empty in a plain listing.</summary>
        public string Location { get; set; }

        /// <summary>Free and total bytes, for drives.</summary>
        public long FreeBytes { get; set; }
        public long TotalBytes { get; set; }

        public bool IsContainer => Kind != EntryKind.File;

        public string SizeText => Kind == EntryKind.File ? FormatSize(Size) : "";

        public string ModifiedText =>
            Modified == default ? "" : Modified.ToString("dd.MM.yyyy HH:mm");

        /// <summary>The grey second line under the name in tiles view.</summary>
        public string Subtitle => !string.IsNullOrEmpty(Location) ? Location : Kind switch
        {
            EntryKind.File => FormatSize(Size),
            EntryKind.Drive when TotalBytes > 0 => $"{FormatSize(FreeBytes)} frei von {FormatSize(TotalBytes)}",
            _ => TypeName
        };

        public static string FormatSize(long bytes)
        {
            if (bytes <= 0) return "0 KB";
            if (bytes < 1024) return "1 KB";

            string[] units = { "KB", "MB", "GB", "TB" };
            double value = bytes / 1024.0;
            int unit = 0;

            while (value >= 1024 && unit < units.Length - 1)
            {
                value /= 1024;
                unit++;
            }

            return value >= 100 || unit == 0
                ? $"{value:0} {units[unit]}"
                : $"{value:0.0} {units[unit]}";
        }

        public BitmapSource Icon
        {
            get
            {
                if (!_iconRequested) { _iconRequested = true; Load(16); }
                return _icon;
            }
            private set { _icon = value; Changed(nameof(Icon)); }
        }

        public BitmapSource LargeIcon
        {
            get
            {
                if (!_largeRequested) { _largeRequested = true; Load(32); }
                return _largeIcon;
            }
            private set { _largeIcon = value; Changed(nameof(LargeIcon)); }
        }

        private void Load(int size)
        {
            if (string.IsNullOrEmpty(ParsingName)) return;
            string parsing = Services.FolderReader.IconTarget(ParsingName);

            IconLoader.Enqueue(() =>
            {
                var image = ShellIcon.Get(parsing, size);
                if (image == null) return;

                var app = System.Windows.Application.Current;
                app?.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (size <= 16) Icon = image;
                    else LargeIcon = image;
                }));
            });
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void Changed(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public override string ToString() => Name;
    }
}
