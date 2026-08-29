using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using XpExplorer.Services;

namespace XpExplorer.Views
{
    /// <summary>
    /// The setup. One executable is both the installer and the program: the download
    /// called Setup carries the finished folder inside it and lays that down, and
    /// what it leaves behind is the file window itself.
    /// </summary>
    public partial class SetupWindow : Window
    {
        private readonly bool _uninstalling;
        private bool _finished;

        public SetupWindow(bool uninstall = false)
        {
            InitializeComponent();

            _uninstalling = uninstall;
            PathText.Text = Installer.InstallDirectory;
            VersionText.Text = "XP Explorer " +
                (System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "0.1.0");

            WinEBox.IsChecked = WinEKey.IsSet;

            if (uninstall)
            {
                Title = "XP Explorer entfernen";
                Subtitle.Text = "Das Programm wird aus Ihrem Benutzerordner entfernt.";
                InstallButton.Content = "Entfernen";
                OptionsPanel.Children.Clear();
                OptionsPanel.Children.Add(new System.Windows.Controls.TextBlock
                {
                    Text = "XP Explorer wird geschlossen und aus " + Installer.InstallDirectory +
                           " entfernt. Windows+E gehört danach wieder Windows. Ihre Einstellungen " +
                           "bleiben erhalten, damit eine spätere Installation sie wiederfindet.",
                    TextWrapping = TextWrapping.Wrap
                });
            }
            else if (Installer.IsInstalled)
            {
                Subtitle.Text = "Eine vorhandene Installation wird aktualisiert.";
                InstallButton.Content = "Aktualisieren";
            }
        }

        private void Log(string line)
        {
            Dispatcher.Invoke(() =>
            {
                LogText.Text += (LogText.Text.Length > 0 ? Environment.NewLine : "") + line;
                LogScroll.ScrollToEnd();
            });
        }

        private async void OnInstall(object sender, RoutedEventArgs e)
        {
            if (_finished)
            {
                if (!_uninstalling) Start();
                Close();
                return;
            }

            var options = new InstallOptions
            {
                StartMenuShortcut = StartMenuBox.IsChecked == true,
                DesktopShortcut = DesktopBox.IsChecked == true,
                TakeWinE = WinEBox.IsChecked == true
            };

            OptionsPanel.Visibility = Visibility.Collapsed;
            ProgressPanel.Visibility = Visibility.Visible;
            InstallButton.IsEnabled = false;
            CancelButton.IsEnabled = false;
            StatusText.Text = _uninstalling ? "Wird entfernt…" : "Wird eingerichtet…";

            bool ok = true;

            try
            {
                if (_uninstalling) await Task.Run(() => Installer.Uninstall(Log));
                else await Task.Run(() => Installer.Install(options, Log));
            }
            catch (Exception ex)
            {
                ok = false;
                Log("Fehlgeschlagen: " + ex.Message);
            }

            _finished = true;
            StatusText.Text = ok
                ? (_uninstalling ? "Entfernt." : "Fertig.")
                : "Mit Fehlern beendet.";
            InstallButton.Content = _uninstalling ? "Schließen" : "Öffnen";
            InstallButton.IsEnabled = true;
            CancelButton.Content = "Schließen";
            CancelButton.IsEnabled = true;
        }

        private void Start()
        {
            try
            {
                if (!Installer.IsInstalled) return;

                Process.Start(new ProcessStartInfo(Installer.InstalledExecutable)
                {
                    UseShellExecute = true,
                    WorkingDirectory = Installer.InstallDirectory
                });
            }
            catch { }
        }

        private void OnCancel(object sender, RoutedEventArgs e) => Close();
    }
}
