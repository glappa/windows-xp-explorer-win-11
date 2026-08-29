using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using XpExplorer.Interop;
using XpExplorer.Model;
using XpExplorer.Services;

namespace XpExplorer.Views
{
    public partial class ExplorerWindow : Window
    {
        private readonly ObservableCollection<FolderTab> _tabs = new ObservableCollection<FolderTab>();
        private FolderTab _tab;
        private ShellContextMenu _shellMenu;
        private IntPtr _handle;

        // The search panel builds itself into the task pane, so its boxes are only
        // reachable through the references kept here.
        // The folder pane is only built when it is first shown, so a window that
        // never opens it pays nothing for it.
        private readonly ObservableCollection<TreeNode> _tree = new ObservableCollection<TreeNode>();
        private DeviceWatcher _devices;
        private TreeNode _drives;
        private bool _treeBuilt;
        private bool _treeSyncing;

        private TextBox _searchName;
        private TextBox _searchText;
        private ComboBox _searchScope;

        /// <summary>The trail of whichever tab is in front.</summary>
        private Navigator Nav => _tab.Nav;

        /// <summary>
        /// Opens one tab per location. Several paths on the command line therefore
        /// come up side by side, which is how a folder handler is expected to behave.
        /// </summary>
        public ExplorerWindow(params string[] locations)
        {
            InitializeComponent();

            Width = AppSettings.Instance.WindowWidth;
            Height = AppSettings.Instance.WindowHeight;

            // Edges that resize, and a maximised size that stops at the taskbar.
            WindowFrame.Attach(this);

            Tabs.ItemsSource = _tabs;
            Relabel();

            Loaded += (_, __) =>
            {
                _handle = new WindowInteropHelper(this).EnsureHandle();

                // A stick that is plugged in should turn up without being asked for.
                _devices = new DeviceWatcher(this);
                _devices.Changed += OnDevicesChanged;

                ApplyFolderPane();

                if (locations == null || locations.Length == 0) NewTab(null);
                else
                    for (int i = 0; i < locations.Length; i++)
                        NewTab(locations[i], activate: i == 0);
            };
        }

        /// <summary>Puts every caption back, after a language change.</summary>
        public void Relabel()
        {
            MenuFile.Content = Lang.T("MenuFile");
            MenuEdit.Content = Lang.T("MenuEdit");
            MenuView.Content = Lang.T("MenuView");
            MenuFavorites.Content = Lang.T("MenuFavorites");
            MenuTools.Content = Lang.T("MenuTools");
            MenuHelp.Content = Lang.T("MenuHelp");

            FoldersLabel.Text = FolderPaneTitle.Text = Lang.T("Folders");
            BackLabel.Text = Lang.T("Back");
            SearchLabel.Text = Lang.T("Search");
            AddressLabel.Text = Lang.T("Address");
            GoLabel.Text = Lang.T("Go");

            HeadName2.Text = HeadName.Text = Lang.T("ColumnName");
            HeadSize2.Text = Lang.T("ColumnSize");
            HeadType2.Text = Lang.T("ColumnType");
            HeadModified2.Text = Lang.T("ColumnModified");
            HeadLocation.Text = Lang.T("ColumnLocation");

            HeadName.Text = Lang.T("ColumnName");
            HeadSize.Text = Lang.T("ColumnSize");
            HeadType.Text = Lang.T("ColumnType");
            HeadModified.Text = Lang.T("ColumnModified");

            if (_tab != null && Nav.Current != null) Load();
        }

        // ---------------------------------------------------------------- tabs

        /// <summary>Opens another tab. In the background it is read but not shown.</summary>
        private FolderTab NewTab(string location, bool activate = true)
        {
            var tab = new FolderTab();
            tab.Nav.Changed += () => OnTabMoved(tab);
            _tabs.Add(tab);

            if (activate) Switch(tab);
            tab.Nav.Go(string.IsNullOrWhiteSpace(location) ? Places.Home : location);

            UpdateTabStrip();
            return tab;
        }

        /// <summary>A tab went somewhere: read it, and redraw if it is the one in front.</summary>
        private void OnTabMoved(FolderTab tab)
        {
            // Going somewhere puts the folder back in view, the way it always did.
            if (tab.Searching)
            {
                StopSearch(tab);
                tab.Searching = false;
                tab.Results = null;
            }

            ReadFolder(tab);
            if (tab == _tab) Show(tab);
        }

        /// <summary>Brings a tab to the front, keeping what was selected in the old one.</summary>
        private void Switch(FolderTab tab)
        {
            if (tab == null || tab == _tab) return;

            RememberSelection();
            foreach (var other in _tabs) other.IsActive = other == tab;
            _tab = tab;

            if (tab.Nav.Current != null) Show(tab);
        }

        /// <summary>Closes a tab. The last one takes the window with it.</summary>
        private void CloseTab(FolderTab tab)
        {
            if (tab == null || !_tabs.Contains(tab)) return;

            StopSearch(tab);

            if (_tabs.Count == 1) { Close(); return; }

            int at = _tabs.IndexOf(tab);
            _tabs.Remove(tab);

            if (tab == _tab)
            {
                _tab = null;
                Switch(_tabs[Math.Min(at, _tabs.Count - 1)]);
            }

            UpdateTabStrip();
        }

        private void RememberSelection()
        {
            if (_tab == null) return;
            _tab.Selection = Entries.SelectedItems.OfType<ShellEntry>()
                .Select(entry => entry.ParsingName).ToList();
        }

        private void RestoreSelection(FolderTab tab)
        {
            if (tab.Selection == null || tab.Selection.Count == 0) return;

            foreach (var entry in tab.Entries)
            {
                if (tab.Selection.Contains(entry.ParsingName, StringComparer.OrdinalIgnoreCase))
                    Entries.SelectedItems.Add(entry);
            }

            if (Entries.SelectedItem is ShellEntry first) Entries.ScrollIntoView(first);
        }

        /// <summary>
        /// The strip can be switched off in the Ansicht menu, which leaves the window
        /// looking exactly like XP again. It comes back on its own for a second tab.
        /// </summary>
        private void UpdateTabStrip() =>
            TabStrip.Visibility = AppSettings.Instance.ShowTabStrip || _tabs.Count > 1
                ? Visibility.Visible
                : Visibility.Collapsed;

        private void OnNewTab(object sender, RoutedEventArgs e) => NewTab(null);

        private void OnTabClick(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is FolderTab tab) Switch(tab);
        }

        private void OnTabClose(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is FolderTab tab) CloseTab(tab);
            e.Handled = true;   // the tab underneath must not take this as a click
        }

        private void OnTabMouseDown(object sender, MouseButtonEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is not FolderTab tab) return;

            if (e.ChangedButton == MouseButton.Middle)
            {
                CloseTab(tab);
                e.Handled = true;
                return;
            }

            if (e.ChangedButton != MouseButton.Right) return;

            ShowMenu((FrameworkElement)sender,
                Command(Lang.T("DuplicateTab"), () => NewTab(tab.Nav.Current)),
                Command(Lang.T("CloseTab"), () => CloseTab(tab)),
                Command(Lang.T("CloseOtherTabs"), () =>
                {
                    foreach (var other in _tabs.Where(t => t != tab).ToList()) CloseTab(other);
                }));
            e.Handled = true;
        }

        /// <summary>Double-clicking the empty part of the strip opens a tab, as elsewhere.</summary>
        private void OnTabStripClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2) NewTab(null);
        }

        // ---------------------------------------------------------------- loading

        /// <summary>Reads the tab in front again and shows the result.</summary>
        private void Load()
        {
            if (_tab == null) return;
            ReadFolder(_tab);
            Show(_tab);
        }

        /// <summary>
        /// Fills a tab from its folder. A tab in the background is read as well, so
        /// its caption and icon are right before anyone looks at it.
        /// </summary>
        private void ReadFolder(FolderTab tab)
        {
            string location = tab.Nav.Current;
            if (location == null) return;

            tab.Entries = FolderReader.Read(location, out string error);
            tab.Error = error;
            tab.Title = FolderReader.DisplayName(location);
            LoadTabIcon(tab, location);
        }

        /// <summary>
        /// The first icon of a session starts up a good deal of the shell, so it is
        /// fetched on the icon thread and put in when it arrives. One that has been
        /// seen before is already in hand and goes straight in.
        /// </summary>
        private void LoadTabIcon(FolderTab tab, string location)
        {
            string target = FolderReader.IconTarget(location);

            var ready = ShellIcon.Cached(target, 16);
            if (ready != null)
            {
                tab.Icon = ready;
                return;
            }

            IconLoader.Enqueue(() =>
            {
                var icon = ShellIcon.Get(target, 16);
                if (icon == null) return;

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    tab.Icon = icon;
                    if (tab != _tab) return;

                    TitleIcon.Source = icon;
                    AddressIcon.Source = icon;
                }));
            });
        }

        /// <summary>Puts a tab on screen: listing, captions, toolbar, task pane.</summary>
        private void Show(FolderTab tab)
        {
            string location = tab.Nav.Current;
            if (location == null) return;

            ApplyViewMode();

            Entries.ItemsSource = tab.Searching ? (System.Collections.IEnumerable)tab.Results : tab.Entries;

            Title = TitleText.Text = tab.Searching ? Lang.T("SearchResults") : tab.Title;
            TitleIcon.Source = tab.Icon;
            AddressIcon.Source = tab.Icon;
            AddressBox.Text = FolderReader.IsMyComputer(location) ? tab.Title : location;

            BackButton.IsEnabled = tab.Nav.CanGoBack;
            ForwardButton.IsEnabled = tab.Nav.CanGoForward;
            UpButton.IsEnabled = tab.Nav.CanGoUp;
            BackImage.Source = (ImageSource)FindResource(tab.Nav.CanGoBack ? "BackIcon" : "BackIconDisabled");
            ForwardImage.Source = (ImageSource)FindResource(tab.Nav.CanGoForward ? "ForwardIcon" : "ForwardIconDisabled");

            if (tab.Searching)
            {
                EmptyNote.Text = Lang.T("SearchNothing");
                EmptyNote.Visibility = tab.Searched && !tab.IsRunning && tab.Results.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            else
            {
                EmptyNote.Text = tab.Error ?? Lang.T("FolderEmpty");
                EmptyNote.Visibility = tab.Entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }

            RestoreSelection(tab);
            SelectInTree(location);
            BuildCards();
            UpdateStatus();
        }

        private void ApplyViewMode()
        {
            bool details = string.Equals(AppSettings.Instance.ViewMode, "Details", StringComparison.OrdinalIgnoreCase);

            // A list of hits carries the folder each one came out of, which needs a
            // column of its own and therefore a second set of headings.
            bool searching = _tab != null && _tab.Searching;

            Entries.ItemTemplate = (DataTemplate)FindResource(
                !details ? "TileTemplate" : searching ? "SearchDetailsTemplate" : "DetailsTemplate");
            Entries.ItemsPanel = (ItemsPanelTemplate)FindResource(details ? "RowsPanel" : "TilesPanel");

            ColumnHeader.Visibility = details && !searching ? Visibility.Visible : Visibility.Collapsed;
            SearchColumnHeader.Visibility = details && searching ? Visibility.Visible : Visibility.Collapsed;

            // Both views wrap or trim inside the viewport, so nothing scrolls sideways.
            ScrollViewer.SetHorizontalScrollBarVisibility(Entries, ScrollBarVisibility.Disabled);
        }

        private void UpdateStatus()
        {
            if (_tab != null && _tab.Searching)
            {
                StatusLeft.Text = _tab.SearchStatus;
                StatusRight.Text = "";
                return;
            }

            int selected = Entries.SelectedItems.Count;

            StatusLeft.Text = selected > 1
                ? Lang.Format("SelectedOf", selected, _tab.Entries.Count)
                : _tab.Entries.Count == 1 ? Lang.T("OneItem") : Lang.Format("ItemCount", _tab.Entries.Count);

            string location = Nav.Current;
            StatusRight.Text = "";

            try
            {
                if (!string.IsNullOrEmpty(location) && !FolderReader.IsMyComputer(location))
                {
                    var drive = new DriveInfo(Path.GetPathRoot(location));
                    if (drive.IsReady)
                        StatusRight.Text = Lang.Format("FreeSpace", ShellEntry.FormatSize(drive.AvailableFreeSpace));
                }
            }
            catch { }
        }

        // ---------------------------------------------------------------- task pane

        private void BuildCards()
        {
            Cards.Children.Clear();

            if (_tab != null && _tab.Searching)
            {
                BuildSearchCard();
                return;
            }

            var tasks = new StackPanel();
            var selection = Entries.SelectedItems.OfType<ShellEntry>().ToList();

            if (CanWriteHere)
                tasks.Children.Add(TaskLink(Lang.T("NewFolder"), NewFolder));

            if (selection.Count == 1)
                tasks.Children.Add(TaskLink(Lang.T("RenameItem"), () => Rename(selection[0])));

            if (selection.Count >= 1)
                tasks.Children.Add(TaskLink(Lang.T("DeleteItem"), () => Delete(selection)));

            if (tasks.Children.Count > 0)
                AddCard(Lang.T("FileAndFolderTasks"), tasks);

            var places = new ItemsControl
            {
                ItemsSource = Places.Other(Nav.Current),
                ItemTemplate = (DataTemplate)FindResource("PlaceTemplate")
            };
            AddCard(Lang.T("OtherPlaces"), places);

            AddCard(Lang.T("DetailsCard"), DetailsBody(selection));
        }

        private bool CanWriteHere =>
            Nav.Current != null && !FolderReader.IsMyComputer(Nav.Current);

        private UIElement DetailsBody(List<ShellEntry> selection)
        {
            var panel = new StackPanel();

            void Line(string text, bool bold = false)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = text,
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                    FontSize = (double)FindResource("SmallFontSize"),
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = (Brush)FindResource("CardForeground")
                });
            }

            if (selection.Count == 1)
            {
                var entry = selection[0];
                Line(entry.Name, bold: true);
                Line(entry.TypeName ?? "");
                if (entry.Kind == EntryKind.File) Line(entry.SizeText);
                if (entry.Kind == EntryKind.Drive && entry.TotalBytes > 0) Line(entry.Subtitle);
                if (!string.IsNullOrEmpty(entry.ModifiedText)) Line(entry.ModifiedText);
            }
            else if (selection.Count > 1)
            {
                Line(Lang.Format("SelectedOf", selection.Count, _tab.Entries.Count), bold: true);
            }
            else
            {
                Line(FolderReader.DisplayName(Nav.Current), bold: true);
                Line(Lang.T(FolderReader.IsMyComputer(Nav.Current) ? "SystemFolder" : "FileFolder"));
            }

            return panel;
        }

        private Button TaskLink(string text, Action action)
        {
            var button = new Button
            {
                Style = (Style)FindResource("TaskLink"),
                Content = new TextBlock
                {
                    Text = text,
                    FontSize = (double)FindResource("SmallFontSize"),
                    TextWrapping = TextWrapping.Wrap
                }
            };
            button.Click += (_, __) => action();
            return button;
        }

        /// <summary>One collapsible panel: rounded header over a lighter body.</summary>
        private void AddCard(string title, UIElement body)
        {
            var content = new Border
            {
                Background = (Brush)FindResource("CardBodyBackground"),
                Padding = new Thickness(10, 5, 10, 5),
                Child = body
            };

            var header = new Border
            {
                Background = (Brush)FindResource("CardHeaderBackground"),
                MinHeight = 23,
                Padding = new Thickness(11, 3, 4, 3),
                CornerRadius = new CornerRadius(3, 3, 0, 0),
                Child = new TextBlock
                {
                    Text = title,
                    FontWeight = FontWeights.Bold,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = (Brush)FindResource("CardForeground")
                }
            };

            var card = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            card.Children.Add(header);
            card.Children.Add(content);

            Cards.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(3, 3, 0, 0),
                ClipToBounds = true,
                Child = card
            });
        }

        private void OnPlaceClick(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is ShellEntry entry)
                Nav.Go(entry.ParsingName);
        }

        // ---------------------------------------------------------------- folder pane

        private void OnToggleFolderPane(object sender, RoutedEventArgs e)
        {
            AppSettings.Instance.ShowFolderPane = !AppSettings.Instance.ShowFolderPane;
            AppSettings.Instance.Save();
            ApplyFolderPane();
        }

        private void ApplyFolderPane()
        {
            bool on = AppSettings.Instance.ShowFolderPane;

            if (on && !_treeBuilt) BuildTree();

            FolderPane.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            TaskPane.Visibility = on ? Visibility.Collapsed : Visibility.Visible;

            if (on && _tab != null) SelectInTree(_tab.Nav.Current);
        }

        private void BuildTree()
        {
            _treeBuilt = true;

            foreach (var node in FolderTree.Roots()) _tree.Add(node);
            _drives = _tree.FirstOrDefault(n => n.IsDrives);

            Tree.ItemsSource = _tree;
        }

        /// <summary>A node is opened for the first time: read what is really in it.</summary>
        private void OnTreeExpanded(object sender, RoutedEventArgs e)
        {
            if ((e.OriginalSource as TreeViewItem)?.DataContext is not TreeNode node) return;
            if (node.Filled) return;

            FolderTree.Fill(node);
        }

        private void OnTreeSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (_treeSyncing) return;
            if (e.NewValue is not TreeNode node || string.IsNullOrEmpty(node.ParsingName)) return;

            Nav.Go(node.ParsingName);
        }

        /// <summary>
        /// Marks where we are, but only among the nodes that are already open - the
        /// pane is not going to unfold half the disk to keep up.
        /// </summary>
        private void SelectInTree(string location)
        {
            if (!_treeBuilt || string.IsNullOrEmpty(location)) return;

            _treeSyncing = true;
            try
            {
                var match = Find(_tree, location);
                if (match != null) match.IsSelected = true;
            }
            finally
            {
                _treeSyncing = false;
            }
        }

        private static TreeNode Find(IEnumerable<TreeNode> nodes, string location)
        {
            foreach (var node in nodes)
            {
                if (string.Equals(node.ParsingName, location, StringComparison.OrdinalIgnoreCase))
                    return node;

                if (!node.Filled || !node.IsExpanded) continue;

                var deeper = Find(node.Children, location);
                if (deeper != null) return deeper;
            }

            return null;
        }

        /// <summary>A drive has come or gone: put the pane and any drive list right.</summary>
        private void OnDevicesChanged()
        {
            if (_drives != null) FolderTree.Resync(_drives);

            foreach (var tab in _tabs)
            {
                if (!FolderReader.IsMyComputer(tab.Nav.Current)) continue;

                ReadFolder(tab);
                if (tab == _tab) Show(tab);
            }
        }

        // ---------------------------------------------------------------- searching

        /// <summary>
        /// The task pane turns into the search panel and back, which is what the
        /// magnifying glass in the toolbar did before it started opening a separate
        /// program.
        /// </summary>
        private void ToggleSearch()
        {
            if (_tab == null) return;

            if (_tab.Searching)
            {
                EndSearch(_tab);
                return;
            }

            _tab.Searching = true;
            _tab.Searched = false;
            _tab.Results = new ObservableCollection<ShellEntry>();
            _tab.Scope = _tab.Nav.Current;
            _tab.SearchStatus = Lang.T("SearchReady");

            Show(_tab);
            _searchName?.Focus();
        }

        private void EndSearch(FolderTab tab)
        {
            StopSearch(tab);
            tab.Searching = false;
            tab.Results = null;
            if (tab == _tab) Show(tab);
        }

        private static void StopSearch(FolderTab tab)
        {
            if (tab?.Cancel == null) return;
            try { tab.Cancel.Cancel(); } catch { }
        }

        private void StartSearch()
        {
            var tab = _tab;
            if (tab == null) return;

            StopSearch(tab);

            tab.NameQuery = _searchName?.Text ?? "";
            tab.TextQuery = _searchText?.Text ?? "";
            tab.Scope = (_searchScope?.SelectedItem as ComboBoxItem)?.Tag as string ?? tab.Nav.Current;
            tab.Results = new ObservableCollection<ShellEntry>();
            tab.Searched = true;
            tab.SearchStatus = Lang.Format("SearchRunning", 0);

            var cancel = new CancellationTokenSource();
            tab.Cancel = cancel;

            Entries.ItemsSource = tab.Results;
            EmptyNote.Visibility = Visibility.Collapsed;
            UpdateStatus();
            BuildCards();

            var query = new FolderSearch.Query
            {
                Root = tab.Scope,
                Name = tab.NameQuery,
                Contains = tab.TextQuery
            };

            var progress = new Progress<FolderSearch.Report>(report => OnSearchProgress(tab, cancel, report));

            FolderSearch.RunAsync(query, progress, cancel.Token)
                .ContinueWith(_ => FinishSearch(tab, cancel),
                    TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void OnSearchProgress(FolderTab tab, CancellationTokenSource cancel, FolderSearch.Report report)
        {
            // An older search whose last findings are still trickling in.
            if (tab.Cancel != cancel || tab.Results == null) return;

            foreach (var entry in report.Found) tab.Results.Add(entry);

            tab.SearchStatus = Lang.Format("SearchRunning", tab.Results.Count);
            if (tab == _tab) UpdateStatus();
        }

        private void FinishSearch(FolderTab tab, CancellationTokenSource cancel)
        {
            if (tab.Cancel != cancel) return;

            bool stopped = cancel.IsCancellationRequested;
            tab.Cancel = null;
            cancel.Dispose();

            int count = tab.Results?.Count ?? 0;
            tab.SearchStatus =
                stopped ? Lang.Format("SearchStopped", count)
                : count >= FolderSearch.ResultLimit ? Lang.Format("SearchLimit", count)
                : Lang.Format("SearchDone", count);

            if (tab != _tab) return;

            UpdateStatus();
            BuildCards();
            EmptyNote.Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>The panel itself: two boxes, a place to look, and one button.</summary>
        private void BuildSearchCard()
        {
            var panel = new StackPanel();

            panel.Children.Add(PaneLabel(Lang.T("SearchByName")));
            _searchName = SearchBox(_tab.NameQuery);
            panel.Children.Add(_searchName);

            panel.Children.Add(PaneLabel(Lang.T("SearchByText")));
            _searchText = SearchBox(_tab.TextQuery);
            panel.Children.Add(_searchText);

            panel.Children.Add(PaneLabel(Lang.T("SearchIn")));
            _searchScope = new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 10),
                FontSize = (double)FindResource("SmallFontSize")
            };
            foreach (var (name, path) in ScopeChoices())
            {
                var item = new ComboBoxItem { Content = name, Tag = path };
                _searchScope.Items.Add(item);
                if (string.Equals(path, _tab.Scope, StringComparison.OrdinalIgnoreCase))
                    _searchScope.SelectedItem = item;
            }
            if (_searchScope.SelectedItem == null && _searchScope.Items.Count > 0)
                _searchScope.SelectedIndex = 0;
            panel.Children.Add(_searchScope);

            bool running = _tab.IsRunning;
            var button = new Button
            {
                Content = Lang.T(running ? "SearchStop" : "SearchStart"),
                Padding = new Thickness(14, 2, 14, 2),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 8),
                FontSize = (double)FindResource("SmallFontSize")
            };
            button.Click += (_, __) => { if (_tab.IsRunning) StopSearch(_tab); else StartSearch(); };
            panel.Children.Add(button);

            panel.Children.Add(new TextBlock
            {
                Text = Lang.T("SearchHint"),
                FontSize = (double)FindResource("SmallFontSize"),
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.75,
                Margin = new Thickness(0, 0, 0, 6),
                Foreground = (Brush)FindResource("CardForeground")
            });

            panel.Children.Add(TaskLink(Lang.T("SearchBack"), () => EndSearch(_tab)));

            AddCard(Lang.T("SearchCompanion"), panel);
        }

        private TextBlock PaneLabel(string text) => new TextBlock
        {
            Text = text,
            FontSize = (double)FindResource("SmallFontSize"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 2),
            Foreground = (Brush)FindResource("CardForeground")
        };

        private TextBox SearchBox(string text)
        {
            var box = new TextBox
            {
                Text = text ?? "",
                Margin = new Thickness(0, 0, 0, 8),
                Padding = new Thickness(2, 1, 2, 1),
                FontSize = (double)FindResource("SmallFontSize")
            };

            // Enter searches, the way it does in every box of this kind.
            box.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter) return;
                StartSearch();
                e.Handled = true;
            };

            return box;
        }

        /// <summary>Where the search may start: here, the drive list, and the usual places.</summary>
        private List<(string Name, string Path)> ScopeChoices()
        {
            var list = new List<(string, string)>();

            string here = _tab.Nav.Current;
            if (here != null) list.Add((FolderReader.DisplayName(here), here));

            void Add(string name, string path)
            {
                if (string.IsNullOrEmpty(path)) return;
                if (list.Any(c => string.Equals(c.Item2, path, StringComparison.OrdinalIgnoreCase))) return;
                list.Add((name, path));
            }

            Add(Lang.T("MyComputer"), FolderReader.MyComputer);
            Add(Lang.T("MyDocuments"), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            Add(Lang.T("Desktop"), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));

            return list.Select(c => (Name: c.Item1, Path: c.Item2)).ToList();
        }

        // ---------------------------------------------------------------- opening

        private void OnEntryActivated(object sender, MouseButtonEventArgs e)
        {
            if ((e.OriginalSource as FrameworkElement)?.DataContext is not ShellEntry entry) return;

            if (entry.IsContainer && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
                NewTab(entry.ParsingName, activate: false);
            else
                Activate(entry);
        }

        /// <summary>The middle button opens a folder in a tab behind this one.</summary>
        private void OnEntryMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Middle) return;
            if ((e.OriginalSource as FrameworkElement)?.DataContext is not ShellEntry entry) return;
            if (!entry.IsContainer) return;

            NewTab(entry.ParsingName, activate: false);
            e.Handled = true;
        }

        private void OnEntryKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Entries.SelectedItem is ShellEntry entry)
            {
                Activate(entry);
                e.Handled = true;
            }
            else if (e.Key == Key.F2 && Entries.SelectedItem is ShellEntry rename)
            {
                Rename(rename);
                e.Handled = true;
            }
            else if (e.Key == Key.Delete)
            {
                Delete(Entries.SelectedItems.OfType<ShellEntry>().ToList());
                e.Handled = true;
            }
            else if (e.Key == Key.Back)
            {
                Nav.Back();
                e.Handled = true;
            }
        }

        private void Activate(ShellEntry entry)
        {
            if (entry == null) return;

            if (entry.IsContainer)
            {
                Nav.Go(entry.ParsingName);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(entry.ParsingName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, entry.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            BuildCards();
            UpdateStatus();
        }

        // ---------------------------------------------------------------- file actions

        private void NewFolder()
        {
            if (!CanWriteHere) return;

            string name = InputDialog.Ask(this, Lang.T("NewFolderPrompt"), Lang.T("NewFolderName"));
            if (name == null) return;

            try
            {
                string path = Path.Combine(Nav.Current, name);
                Directory.CreateDirectory(path);
                Load();
                Select(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, name, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Rename(ShellEntry entry)
        {
            if (entry == null || entry.Kind == EntryKind.Drive) return;

            string name = InputDialog.Ask(this, Lang.T("RenamePrompt"), entry.Name);
            if (name == null || name == entry.Name) return;

            try
            {
                string target = Path.Combine(Path.GetDirectoryName(entry.ParsingName) ?? "", name);
                if (entry.IsContainer) Directory.Move(entry.ParsingName, target);
                else File.Move(entry.ParsingName, target);

                Load();
                Select(target);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, entry.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Delete(List<ShellEntry> selection)
        {
            selection = selection?.Where(s => s.Kind != EntryKind.Drive).ToList();
            if (selection == null || selection.Count == 0) return;

            string what = selection.Count == 1
                ? selection[0].Name
                : Lang.Format("ItemCount", selection.Count);

            if (MessageBox.Show(this, Lang.Format("ConfirmDelete", what), Lang.T("ConfirmDeleteTitle"),
                    MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
                return;

            foreach (var entry in selection)
            {
                try
                {
                    // Into the recycle bin, not gone for good.
                    if (entry.IsContainer)
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(entry.ParsingName,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                    else
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(entry.ParsingName,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, entry.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }

            Load();
        }

        private void Select(string path)
        {
            var match = _tab.Entries.FirstOrDefault(
                e => string.Equals(e.ParsingName, path, StringComparison.OrdinalIgnoreCase));
            if (match == null) return;

            Entries.SelectedItem = match;
            Entries.ScrollIntoView(match);
        }

        // ---------------------------------------------------------------- keyboard

        private void OnWindowKey(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                switch (e.Key)
                {
                    case Key.T:
                        NewTab(null);
                        e.Handled = true;
                        return;

                    case Key.W:
                        CloseTab(_tab);
                        e.Handled = true;
                        return;

                    case Key.Tab:
                        Step(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : 1);
                        e.Handled = true;
                        return;

                    case Key.F:
                        ToggleSearch();
                        e.Handled = true;
                        return;

                    case Key.L:
                        AddressBox.SelectAll();
                        AddressBox.Focus();
                        e.Handled = true;
                        return;
                }

                // Ctrl and a digit picks a tab, Ctrl+9 the last one.
                if (e.Key >= Key.D1 && e.Key <= Key.D9)
                {
                    int index = e.Key == Key.D9 ? _tabs.Count - 1 : e.Key - Key.D1;
                    if (index >= 0 && index < _tabs.Count) Switch(_tabs[index]);
                    e.Handled = true;
                }

                return;
            }

            if (e.Key == Key.F3) { ToggleSearch(); e.Handled = true; }
            else if (e.Key == Key.F5) { Load(); e.Handled = true; }
            else if (e.Key == Key.F4) { AddressBox.SelectAll(); AddressBox.Focus(); e.Handled = true; }
            else if (e.Key == Key.System && e.SystemKey == Key.Left) { Nav.Back(); e.Handled = true; }
            else if (e.Key == Key.System && e.SystemKey == Key.Right) { Nav.Forward(); e.Handled = true; }
            else if (e.Key == Key.System && e.SystemKey == Key.Up) { Nav.Up(); e.Handled = true; }
        }

        private void Step(int by)
        {
            if (_tabs.Count < 2) return;
            int at = _tabs.IndexOf(_tab);
            Switch(_tabs[(at + by + _tabs.Count) % _tabs.Count]);
        }

        // ---------------------------------------------------------------- shell context menu

        private void OnEntryRightClick(object sender, MouseButtonEventArgs e)
        {
            if ((e.OriginalSource as FrameworkElement)?.DataContext is not ShellEntry entry) return;

            Entries.SelectedItem = entry;

            var menu = new ContextMenu();
            if (entry.IsContainer)
            {
                menu.Items.Add(Command(Lang.T("OpenInNewTab"),
                    () => NewTab(entry.ParsingName, activate: false)));
                menu.Items.Add(new Separator());
            }

            _shellMenu?.Dispose();
            _shellMenu = new ShellContextMenu();

            bool extended = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
            if (_shellMenu.Open(entry.ParsingName, _handle, extended))
            {
                AddShellEntries(menu.Items, _shellMenu.Entries);
            }
            else
            {
                _shellMenu.Dispose();
                _shellMenu = null;
                menu.Items.Add(Command(Lang.T("OpenItem"), () => Activate(entry)));
            }

            menu.Closed += (_, __) => { _shellMenu?.Dispose(); _shellMenu = null; Load(); };
            menu.PlacementTarget = e.OriginalSource as UIElement;
            menu.IsOpen = true;
            e.Handled = true;
        }

        private void AddShellEntries(ItemCollection into, List<ShellMenuEntry> entries)
        {
            foreach (var entry in entries)
            {
                if (entry.IsSeparator)
                {
                    if (into.Count > 0 && into[into.Count - 1] is not Separator) into.Add(new Separator());
                    continue;
                }

                var element = new MenuItem { Header = entry.Text, IsEnabled = entry.IsEnabled };

                if (entry.HasChildren)
                {
                    AddShellEntries(element.Items, entry.Children);
                }
                else
                {
                    uint id = entry.Id;
                    element.Click += (_, __) =>
                    {
                        var shell = _shellMenu;
                        _shellMenu = null;
                        shell?.Invoke(id);
                        shell?.Dispose();
                    };
                }

                into.Add(element);
            }

            while (into.Count > 0 && into[into.Count - 1] is Separator) into.RemoveAt(into.Count - 1);
        }

        private static MenuItem Command(string header, Action action)
        {
            var item = new MenuItem { Header = header };
            item.Click += (_, __) => action();
            return item;
        }

        private void ShowMenu(FrameworkElement anchor, params MenuItem[] items)
        {
            var menu = new ContextMenu
            {
                PlacementTarget = anchor,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom
            };
            foreach (var item in items) menu.Items.Add(item);
            menu.IsOpen = true;
        }

        // ---------------------------------------------------------------- toolbar and menus

        private void OnBack(object sender, RoutedEventArgs e) => Nav.Back();
        private void OnForward(object sender, RoutedEventArgs e) => Nav.Forward();
        private void OnUp(object sender, RoutedEventArgs e) => Nav.Up();

        private void OnGo(object sender, RoutedEventArgs e) => GoToTyped();

        private void OnAddressKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            GoToTyped();
            e.Handled = true;
        }

        private void GoToTyped()
        {
            string target = Navigator.Resolve(AddressBox.Text);
            if (target == null)
            {
                MessageBox.Show(this, Lang.T("NotFound"), Lang.T("Address"),
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            Nav.Go(target);
        }

        private void OnSearch(object sender, RoutedEventArgs e) => ToggleSearch();

        private void OnFileMenu(object sender, RoutedEventArgs e) =>
            ShowMenu((FrameworkElement)sender,
                Command(Lang.T("NewTab"), () => NewTab(null)),
                Command(Lang.T("CloseTab"), () => CloseTab(_tab)),
                Command(Lang.T("NewFolder"), NewFolder),
                Command(Lang.T("OpenItem"), () => Activate(Entries.SelectedItem as ShellEntry)));

        private void OnEditMenu(object sender, RoutedEventArgs e) =>
            ShowMenu((FrameworkElement)sender,
                Command(Lang.T("RenameItem"), () => Rename(Entries.SelectedItem as ShellEntry)),
                Command(Lang.T("DeleteItem"), () => Delete(Entries.SelectedItems.OfType<ShellEntry>().ToList())));

        private void OnViewMenu(object sender, RoutedEventArgs e)
        {
            var strip = Command(Lang.T("TabBar"), ToggleTabStrip);
            strip.IsCheckable = true;
            strip.IsChecked = AppSettings.Instance.ShowTabStrip;

            var folders = Command(Lang.T("Folders"), () => OnToggleFolderPane(null, null));
            folders.IsCheckable = true;
            folders.IsChecked = AppSettings.Instance.ShowFolderPane;

            ShowMenu((FrameworkElement)sender,
                Command(Lang.T("ViewTiles"), () => SetView("Tiles")),
                Command(Lang.T("ViewDetails"), () => SetView("Details")),
                folders,
                strip);
        }

        private void ToggleTabStrip()
        {
            AppSettings.Instance.ShowTabStrip = !AppSettings.Instance.ShowTabStrip;
            AppSettings.Instance.Save();
            UpdateTabStrip();
        }

        private void SetView(string mode)
        {
            AppSettings.Instance.ViewMode = mode;
            AppSettings.Instance.Save();
            ApplyViewMode();
        }

        private void OnFavoritesMenu(object sender, RoutedEventArgs e)
        {
            var items = Places.Other(Nav.Current)
                .Select(place => Command(place.Name, () => Nav.Go(place.ParsingName)))
                .ToArray();
            ShowMenu((FrameworkElement)sender, items);
        }

        private void OnToolsMenu(object sender, RoutedEventArgs e)
        {
            var winE = Command(Lang.T("WinEKeyItem"), ToggleWinEKey);
            winE.IsCheckable = true;
            winE.IsChecked = WinEKey.IsSet;

            ShowMenu((FrameworkElement)sender,
                Command(Lang.T("SearchCompanion"), ToggleSearch),
                winE);
        }

        /// <summary>
        /// Hands Windows+E over to this window, or gives it back. The entry sits under
        /// this account only; nothing Windows ships is touched.
        /// </summary>
        private void ToggleWinEKey()
        {
            string error;
            bool done = WinEKey.IsSet ? WinEKey.Clear(out error) : WinEKey.Set(out error);

            if (!done)
                MessageBox.Show(this, Lang.Format("WinEKeyFailed", error), Lang.T("WinEKeyItem"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void OnHelpMenu(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://github.com/glappa/windows-xp-explorer-win-11")
                { UseShellExecute = true });
            }
            catch { }
        }

        // ---------------------------------------------------------------- window chrome

        private void OnTitleBarDrag(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2) { OnMaximise(sender, e); return; }
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        private void OnMinimise(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void OnMaximise(object sender, RoutedEventArgs e) =>
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

        private void OnClose(object sender, RoutedEventArgs e) => Close();

        /// <summary>
        /// A maximised window has no rounded corners to show, and the button in the
        /// caption turns into the one that puts the window back.
        /// </summary>
        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);

            bool maximised = WindowState == WindowState.Maximized;
            var square = new CornerRadius(0);

            RootFrame.CornerRadius = maximised ? square : (CornerRadius)FindResource("WindowCornerRadius");
            TitleFill.CornerRadius = RootFrame.CornerRadius;
            TitleEdgeL.CornerRadius = maximised ? square : new CornerRadius(8, 0, 0, 0);
            TitleEdgeR.CornerRadius = maximised ? square : new CornerRadius(0, 8, 0, 0);

            MaxGlyph.Visibility = maximised ? Visibility.Collapsed : Visibility.Visible;
            RestoreGlyph.Visibility = maximised ? Visibility.Visible : Visibility.Collapsed;
            ResizeGrip.Visibility = maximised ? Visibility.Hidden : Visibility.Visible;
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (WindowState == WindowState.Normal)
            {
                AppSettings.Instance.WindowWidth = Width;
                AppSettings.Instance.WindowHeight = Height;
                AppSettings.Instance.Save();
            }

            foreach (var tab in _tabs) StopSearch(tab);
            _devices?.Dispose();

            _shellMenu?.Dispose();
            base.OnClosing(e);
        }
    }
}
