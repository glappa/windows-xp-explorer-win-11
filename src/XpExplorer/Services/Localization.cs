using System;
using System.Collections.Generic;
using System.Globalization;

namespace XpExplorer.Services
{
    /// <summary>
    /// Two hand-kept string tables, arranged the way retro-menu-win11 does it, so the
    /// two programs speak the same language without sharing a project.
    /// </summary>
    public static class Lang
    {
        private static readonly Dictionary<string, string> De = new()
        {
            ["MyComputer"] = "Arbeitsplatz",
            ["MyDocuments"] = "Eigene Dateien",
            ["MyPictures"] = "Eigene Bilder",
            ["MyMusic"] = "Eigene Musik",
            ["Desktop"] = "Desktop",

            ["FileFolder"] = "Dateiordner",
            ["SystemFolder"] = "Systemordner",
            ["File"] = "Datei",
            ["LocalDisk"] = "Lokaler Datenträger",

            ["AccessDenied"] = "Auf diesen Ordner kann nicht zugegriffen werden.",
            ["NotFound"] = "Dieser Ordner wurde nicht gefunden.",
            ["FolderEmpty"] = "Dieser Ordner ist leer.",

            ["MenuFile"] = "Datei",
            ["MenuEdit"] = "Bearbeiten",
            ["MenuView"] = "Ansicht",
            ["MenuFavorites"] = "Favoriten",
            ["MenuTools"] = "Extras",
            ["MenuHelp"] = "?",

            ["Back"] = "Zurück",
            ["Forward"] = "Vorwärts",
            ["Up"] = "Aufwärts",
            ["Search"] = "Suchen",
            ["Views"] = "Ansichten",
            ["Address"] = "Adresse",
            ["Go"] = "Wechseln zu",

            ["FileAndFolderTasks"] = "Datei- und Ordneraufgaben",
            ["OtherPlaces"] = "Andere Orte",
            ["DetailsCard"] = "Details",

            ["NewFolder"] = "Neuen Ordner erstellen",
            ["RenameItem"] = "Umbenennen",
            ["DeleteItem"] = "Löschen",
            ["OpenItem"] = "Öffnen",
            ["Properties"] = "Eigenschaften",

            ["ColumnName"] = "Name",
            ["ColumnSize"] = "Größe",
            ["ColumnType"] = "Typ",
            ["ColumnModified"] = "Geändert am",

            ["ViewTiles"] = "Kacheln",
            ["ColumnLocation"] = "In Ordner",
            ["Folders"] = "Ordner",
            ["Downloads"] = "Downloads",
            ["DriveAdded"] = "Neues Laufwerk: {0}",
            ["DriveRemoved"] = "Laufwerk entfernt",
            ["SearchCompanion"] = "Suchen",
            ["SearchByName"] = "Gesamter oder Teil des Dateinamens:",
            ["SearchByText"] = "Ein Wort oder ein Satz in der Datei:",
            ["SearchIn"] = "Suchen in:",
            ["SearchStart"] = "Suchen",
            ["SearchStop"] = "Anhalten",
            ["SearchBack"] = "Zurück zu den Ordneraufgaben",
            ["SearchResults"] = "Suchergebnisse",
            ["SearchHint"] = "Sternchen und Fragezeichen sind erlaubt, etwa *.txt oder brief?.doc.",
            ["SearchReady"] = "Bereit zum Suchen",
            ["SearchRunning"] = "Suche läuft – {0} gefunden",
            ["SearchDone"] = "Suche beendet – {0} gefunden",
            ["SearchStopped"] = "Suche angehalten – {0} gefunden",
            ["SearchLimit"] = "Zu viele Treffer – die ersten {0} werden gezeigt",
            ["SearchNothing"] = "Nichts gefunden.",
            ["WinEKeyItem"] = "Windows+E öffnet dieses Fenster",
            ["WinEKeyNoPath"] = "Der eigene Pfad lässt sich nicht ermitteln.",
            ["WinEKeyFailed"] = "Windows+E konnte nicht umgestellt werden: {0}",
            ["TabBar"] = "Registerkartenleiste",
            ["NewTab"] = "Neue Registerkarte",
            ["CloseTab"] = "Registerkarte schließen",
            ["CloseOtherTabs"] = "Andere Registerkarten schließen",
            ["DuplicateTab"] = "Registerkarte duplizieren",
            ["OpenInNewTab"] = "In neuer Registerkarte öffnen",
            ["ViewDetails"] = "Details",

            ["ItemCount"] = "{0} Objekte",
            ["OneItem"] = "1 Objekt",
            ["SelectedOf"] = "{0} von {1} Objekten ausgewählt",
            ["FreeSpace"] = "Freier Speicher: {0}",

            ["ConfirmDeleteTitle"] = "Löschen bestätigen",
            ["ConfirmDelete"] = "Soll \"{0}\" in den Papierkorb verschoben werden?",
            ["NewFolderName"] = "Neuer Ordner",
            ["NewFolderPrompt"] = "Name des neuen Ordners:",
            ["RenamePrompt"] = "Neuer Name:",
            ["Ok"] = "OK",
            ["Cancel"] = "Abbrechen",
        };

        private static readonly Dictionary<string, string> En = new()
        {
            ["MyComputer"] = "My Computer",
            ["MyDocuments"] = "My Documents",
            ["MyPictures"] = "My Pictures",
            ["MyMusic"] = "My Music",
            ["Desktop"] = "Desktop",

            ["FileFolder"] = "File Folder",
            ["SystemFolder"] = "System Folder",
            ["File"] = "File",
            ["LocalDisk"] = "Local Disk",

            ["AccessDenied"] = "This folder cannot be opened.",
            ["NotFound"] = "This folder was not found.",
            ["FolderEmpty"] = "This folder is empty.",

            ["MenuFile"] = "File",
            ["MenuEdit"] = "Edit",
            ["MenuView"] = "View",
            ["MenuFavorites"] = "Favorites",
            ["MenuTools"] = "Tools",
            ["MenuHelp"] = "Help",

            ["Back"] = "Back",
            ["Forward"] = "Forward",
            ["Up"] = "Up",
            ["Search"] = "Search",
            ["Views"] = "Views",
            ["Address"] = "Address",
            ["Go"] = "Go",

            ["FileAndFolderTasks"] = "File and Folder Tasks",
            ["OtherPlaces"] = "Other Places",
            ["DetailsCard"] = "Details",

            ["NewFolder"] = "Make a new folder",
            ["RenameItem"] = "Rename",
            ["DeleteItem"] = "Delete",
            ["OpenItem"] = "Open",
            ["Properties"] = "Properties",

            ["ColumnName"] = "Name",
            ["ColumnSize"] = "Size",
            ["ColumnType"] = "Type",
            ["ColumnModified"] = "Date Modified",

            ["ViewTiles"] = "Tiles",
            ["ColumnLocation"] = "In Folder",
            ["Folders"] = "Folders",
            ["Downloads"] = "Downloads",
            ["DriveAdded"] = "New drive: {0}",
            ["DriveRemoved"] = "Drive removed",
            ["SearchCompanion"] = "Search",
            ["SearchByName"] = "All or part of the file name:",
            ["SearchByText"] = "A word or phrase in the file:",
            ["SearchIn"] = "Look in:",
            ["SearchStart"] = "Search",
            ["SearchStop"] = "Stop",
            ["SearchBack"] = "Back to file and folder tasks",
            ["SearchResults"] = "Search Results",
            ["SearchHint"] = "Asterisks and question marks work, e.g. *.txt or letter?.doc.",
            ["SearchReady"] = "Ready to search",
            ["SearchRunning"] = "Searching - {0} found",
            ["SearchDone"] = "Search finished - {0} found",
            ["SearchStopped"] = "Search stopped - {0} found",
            ["SearchLimit"] = "Too many hits - showing the first {0}",
            ["SearchNothing"] = "Nothing found.",
            ["WinEKeyItem"] = "Windows+E opens this window",
            ["WinEKeyNoPath"] = "Cannot work out where this program is.",
            ["WinEKeyFailed"] = "Windows+E could not be changed over: {0}",
            ["TabBar"] = "Tab Bar",
            ["NewTab"] = "New Tab",
            ["CloseTab"] = "Close Tab",
            ["CloseOtherTabs"] = "Close Other Tabs",
            ["DuplicateTab"] = "Duplicate Tab",
            ["OpenInNewTab"] = "Open in New Tab",
            ["ViewDetails"] = "Details",

            ["ItemCount"] = "{0} items",
            ["OneItem"] = "1 item",
            ["SelectedOf"] = "{0} of {1} items selected",
            ["FreeSpace"] = "Free space: {0}",

            ["ConfirmDeleteTitle"] = "Confirm delete",
            ["ConfirmDelete"] = "Move \"{0}\" to the Recycle Bin?",
            ["NewFolderName"] = "New Folder",
            ["NewFolderPrompt"] = "Name of the new folder:",
            ["RenamePrompt"] = "New name:",
            ["Ok"] = "OK",
            ["Cancel"] = "Cancel",
        };

        private static Dictionary<string, string> _active = En;

        public static string Current { get; private set; } = "en";

        public static void Apply(string setting, string retroBarLanguage)
        {
            string choice = setting;

            if (string.IsNullOrWhiteSpace(choice) || choice == "auto")
            {
                if (!string.IsNullOrWhiteSpace(retroBarLanguage))
                    choice = retroBarLanguage.StartsWith("Deutsch", StringComparison.OrdinalIgnoreCase) ? "de" : "en";
                else
                    choice = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            }

            Current = string.Equals(choice, "de", StringComparison.OrdinalIgnoreCase) ? "de" : "en";
            _active = Current == "de" ? De : En;
        }

        public static string T(string key) =>
            _active.TryGetValue(key, out var value) ? value : key;

        public static string Format(string key, params object[] args) =>
            string.Format(T(key), args);
    }
}
