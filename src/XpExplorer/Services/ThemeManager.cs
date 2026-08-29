using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace XpExplorer.Services
{
    /// <summary>
    /// The same theme names retro-menu-win11 uses, so the taskbar, the start menu
    /// and this window can all follow one setting in RetroBar.
    /// </summary>
    public static class ThemeManager
    {
        private static readonly (string Name, string File)[] Catalog =
        {
            ("Windows XP Blue", "XPBlue"),
            ("Windows XP Olive Green", "XPOlive"),
            ("Windows XP Silver", "XPSilver"),
        };

        private static readonly Dictionary<string, string> RetroBarAliases =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["Windows XP Blue"] = "Windows XP Blue",
                ["Windows XP Embedded Style"] = "Windows XP Blue",
                ["Windows XP Olive Green"] = "Windows XP Olive Green",
                ["Windows XP Silver"] = "Windows XP Silver",
                ["Windows XP Royale"] = "Windows XP Blue",
                ["Windows XP Royale Noir"] = "Windows XP Blue",
                ["Watercolor"] = "Windows XP Blue",
                ["Windows Vista Basic"] = "Windows XP Blue",
                ["Windows Vista Aero"] = "Windows XP Blue",
                ["System XP"] = "Windows XP Blue",
                ["System Vista"] = "Windows XP Blue",
                ["Windows XP Classic"] = "Windows XP Silver",
                ["Windows 2000"] = "Windows XP Silver",
                ["Windows Me"] = "Windows XP Silver",
                ["Windows 95-98"] = "Windows XP Silver",
                ["System"] = "Windows XP Silver",
            };

        public static IEnumerable<string> Names => Catalog.Select(c => c.Name);

        public static string Current { get; private set; }

        public static string MapFromRetroBar(string retroBarTheme)
        {
            if (string.IsNullOrWhiteSpace(retroBarTheme)) return "Windows XP Blue";
            return RetroBarAliases.TryGetValue(retroBarTheme, out var mapped) ? mapped : "Windows XP Blue";
        }

        public static void Apply(string name)
        {
            var entry = Catalog.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
            if (entry.File == null) entry = Catalog[0];

            var uri = new Uri($"/XpExplorer;component/Themes/{entry.File}.xaml", UriKind.Relative);
            var dictionary = (ResourceDictionary)Application.LoadComponent(uri);

            var merged = Application.Current.Resources.MergedDictionaries;
            if (merged.Count == 0) merged.Add(dictionary);
            else merged[0] = dictionary;

            Current = entry.Name;
        }
    }
}
