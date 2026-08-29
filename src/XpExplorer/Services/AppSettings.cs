using System;
using System.IO;
using System.Text.Json;

namespace XpExplorer.Services
{
    public sealed class AppSettings
    {
        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions { WriteIndented = true };

        public static string Folder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XpExplorerWin11");

        public static string FilePath => Path.Combine(Folder, "settings.json");

        public static AppSettings Instance { get; private set; } = new AppSettings();

        // ---- persisted state ----
        public string Theme { get; set; } = "Windows XP Blue";

        /// <summary>Take the theme from RetroBar, so bar, menu and window agree.</summary>
        public bool FollowRetroBarTheme { get; set; } = true;

        public string Language { get; set; } = "auto";

        /// <summary>Tiles or Details.</summary>
        public string ViewMode { get; set; } = "Tiles";

        /// <summary>
        /// Keep the tab strip in sight even with a single tab. Off, the window
        /// looks exactly like XP again until a second tab is opened.
        /// </summary>
        public bool ShowTabStrip { get; set; } = true;

        public bool ShowTaskPane { get; set; } = true;

        /// <summary>
        /// Show the folder pane on the left instead of the task pane - the drives
        /// stay in sight the way they do in the file window of Windows 11.
        /// </summary>
        public bool ShowFolderPane { get; set; } = false;

        public double WindowWidth { get; set; } = 900;
        public double WindowHeight { get; set; } = 620;

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions);
                    if (loaded != null) Instance = loaded;
                }
            }
            catch
            {
                Instance = new AppSettings();
            }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
            }
            catch { /* a read-only profile must not take the window down */ }
        }
    }
}
