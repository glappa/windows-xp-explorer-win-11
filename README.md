# windows-xp-explorer-win-11

Ein Dateifenster im Stil von Windows XP für Windows 11 – das dritte Stück neben
[RetroBar](https://github.com/dremin/RetroBar) für die Taskleiste und
[retro-menu-win11](https://github.com/glappa/retro-menu-win11) für das Startmenü.

Windows 11 hat den Explorer neu gebaut: dunkles Band, Registerkarten, kein
Aufgabenbereich. Dieses Programm bringt die alte Anordnung zurück – Menüleiste,
Symbolleiste mit den grünen Pfeilen, Adressleiste, den blauen Aufgabenbereich links
und die Statusleiste unten.

![Das Fenster](docs/screenshot.png)

## Was es kann

* **Navigieren** – Doppelklick, Zurück, Vorwärts, Aufwärts, Adressleiste, Rücktaste.
  Der Verlauf verhält sich wie erwartet: wer zurückgeht und dann woanders hin, wirft
  den Vorwärtspfad weg.
* **Registerkarten** – wie im Windows-11-Explorer, nur als Reiter im Stil der alten
  Dialoge. Strg+T öffnet eine, Strg+W schließt sie, Strg+Tab wechselt, Strg+1 bis
  Strg+9 springt hin. Ein Ordner mit der mittleren Maustaste oder mit Strg beim
  Doppelklick landet in einer Registerkarte dahinter. Jede führt ihren eigenen
  Verlauf und behält ihre Auswahl. Wem das zu neu ist, blendet die Leiste unter
  *Ansicht* aus – dann sieht das Fenster wieder genau wie XP aus, bis eine zweite
  Registerkarte aufgeht.
* **Ein Fenster, das sich ziehen lässt** – an jeder Kante und jeder Ecke, mit dem
  Griff unten rechts, und maximiert bis an die Taskleiste statt darüber.
* **Zwei Ansichten** – Kacheln (Symbol, Name, zweite Zeile) und Details (Name, Größe,
  Typ, Geändert am).
* **Eine eigene Suche**, kein Umweg über die Windows-Suche. Der Aufgabenbereich wird
  zum Suchfeld, so wie damals: Name (auch `*.txt` oder `brief?.doc`), ein Wort im
  Dateiinhalt, und wo gesucht werden soll. Treffer erscheinen einzeln, während noch
  gesucht wird, mit der Spalte „In Ordner"; die Statusleiste zählt mit. Anhalten geht
  jederzeit, F3 oder Strg+F öffnet und schließt das Feld.
* **Die Ordnerleiste** links – Desktop, Eigene Dateien, Bilder, Musik, Downloads und
  darunter der Arbeitsplatz mit *allen* Laufwerken, aufklappbar bis in den letzten
  Unterordner. Das ist die Leiste, die Windows 11 immer offen hat, nur im alten
  Anstrich; der Knopf *Ordner* in der Symbolleiste schaltet sie ein und aus, so wie
  XP das auch tat. Gelesen wird immer nur der Zweig, den man aufklappt.
* **Neue Laufwerke kommen von selbst** – ein USB-Stick steht in der Leiste und im
  Arbeitsplatz, sobald er steckt, und ist beim Abziehen wieder weg. Windows sagt
  Bescheid (`WM_DEVICECHANGE`), und für alles, was sich stillschweigend verabschiedet
  – eine Freigabe, die abreißt –, werden zusätzlich alle vier Sekunden die
  Laufwerksbuchstaben verglichen. Das kostet einen Aufruf, der keine Platte anfasst.
* **Der Aufgabenbereich** mit den drei Karten: Datei- und Ordneraufgaben, Andere Orte,
  Details. Die Aufgaben richten sich nach der Auswahl, so wie damals.
* **Das echte Explorer-Kontextmenü** auf jedem Eintrag – Öffnen, Senden an ▸,
  Ausschneiden, Kopieren, Löschen, Eigenschaften und was Shell-Erweiterungen
  beisteuern, nur im Retro-Anstrich statt als Windows-11-Popup. Umschalt zeigt die
  erweiterten Befehle.
* **Anlegen, Umbenennen, Löschen** – gelöscht wird in den Papierkorb, nicht endgültig.
* **Arbeitsplatz** mit den Laufwerken samt freiem und belegtem Speicher.
* **Echte Symbole** vom Shell, in der Auflösung, die Windows liefert.

![Die Ordnerleiste mit allen Laufwerken](docs/ordner.png)

![Die Suche, während sie läuft](docs/suche.png)

## Zusammenspiel mit den anderen beiden

* **Ein Design für alle drei.** Das Fenster liest RetroBars `settings.json` mit und
  übernimmt dessen Design und Sprache – dieselben Namen, die auch retro-menu-win11
  verwendet. Taskleiste, Startmenü und Dateifenster passen damit ohne Zutun zusammen.
* **Ordner aus dem Startmenü landen hier.** Ist dieses Programm installiert, öffnet
  retro-menu-win11 „Eigene Dateien", „Arbeitsplatz" und die anderen Orte damit statt
  mit dem Windows-Explorer. Abschaltbar in dessen Einstellungen.
* **Als Ordnerziel aufrufbar**: `XpExplorer.exe "C:\Pfad"` öffnet dort. Auch
  `shell:Personal` und Verwandte werden verstanden; was kein Ordner auf der Platte
  ist – die Systemsteuerung etwa – geht an den Windows-Explorer weiter. Mehrere
  Pfade hintereinander öffnen je eine Registerkarte.

## Windows+E

Windows+E und der Ordner-Knopf in der Taskleiste gehen beide über ein einziges Verb in
der Registrierung: `opennewwindow` an der Klasse, die für das Dateifenster steht. Steht
dieses Verb unter `HKEY_CURRENT_USER`, gilt es vor dem, was Windows mitbringt.

**Extras → „Windows+E öffnet dieses Fenster"** setzt genau diesen einen Eintrag – für
dieses Konto, nicht für den Rechner, und ohne an irgendetwas zu rühren, was Windows
gehört. Der Haken wieder heraus entfernt ihn, und Windows+E gehört wieder Windows.
Ohne Fenster geht es auch:

```bash
XpExplorer.exe --win-e=on
```

```bash
XpExplorer.exe --win-e=off
```

Windows+E landet dann im Arbeitsplatz, so wie es das unter XP immer tat.

Ein Haken: der Eintrag zeigt auf die Datei, die ihn gesetzt hat. Wandert das Programm
später woanders hin, muss der Schalter dort einmal neu gesetzt werden – solange die
alte Datei noch existiert, holt das Programm das beim nächsten Start von selbst nach.

## Installation

Unter [Releases](https://github.com/glappa/windows-xp-explorer-win-11/releases) liegen
zwei Dateien samt SHA-256-Prüfsummen. Beide setzen nichts voraus – kein .NET, kein
Administrator, nichts außerhalb des eigenen Benutzerkontos.

| Datei | Für wen |
| --- | --- |
| `XpExplorer-Setup-x64.exe` | Der übliche Weg. Doppelklick, ein kleiner Assistent, fertig. Legt das Programm nach `%LocalAppData%\Programs\XpExplorer`, auf Wunsch mit Verknüpfung im Startmenü und Windows+E. |
| `XpExplorer-portable-x64.zip` | Auspacken und starten. Ändert nichts am System. |

Wieder los wird man es über die Programmliste von Windows oder mit
`XpExplorer.exe --uninstall`; die Einstellungen in `%AppData%\XpExplorerWin11` bleiben
dabei liegen. Für Skripte gibt es `--install` ohne Rückfragen.

### Warum das Setup so groß ist

Weil es den fertigen Programmordner in sich trägt, statt sich selbst zu kopieren. Eine
gepackte Einzeldatei muss sich bei **jedem** Start erst auspacken, und das kostet
messbar:

| Bauart | warmer Start | erster Start |
| --- | --- | --- |
| Ordner (was eingerichtet wird) | **452 ms** | 830 ms |
| gepackte Einzeldatei | 672 ms | 4162 ms |

Gemessen von `Start-Process` bis das Fenster steht, Median aus fünf Läufen.
ReadyToRun bringt hier übrigens nichts (452 gegen 456 ms) – die Zeit steckt nicht im
Übersetzen, sondern im Auspacken.

### Selber bauen

```bash
git clone https://github.com/glappa/windows-xp-explorer-win-11.git
```

```bash
dotnet build src/XpExplorer/XpExplorer.csproj -c Release
```

Dafür wird das .NET 8 SDK gebraucht. `release.ps1` baut beide Ausgabedateien,
`release.ps1 -Publish` legt daraus die GitHub-Ausgabe an.

## Woher die Maße stammen

Wie beim Startmenü: nichts geraten, sondern an einer originalgetreuen Nachbildung des
Shells Pixel für Pixel abgemessen.

| Teil | Gemessen |
| --- | --- |
| Titelleiste | 28 px hoch, 13 Verlaufsstufen, 8 px runde obere Ecken, blaue Kanten links und rechts |
| Fensterknöpfe | 21 px, 3 px Radius, radialer Verlauf ab 90 %/90 % – blau bzw. `#CC4600` für Schließen |
| Aufgabenbereich | 180 px breit, 10 px Rand, Verlauf `#748AFF → #4057D3` |
| Kartenkopf | 23 px, `#F0F0FF → #A8BCFF` waagerecht, Text `#0C327D` fett |
| Kartenkörper | `#B4C8FB → #A4B9FB → #B4C8FB` waagerecht |
| Symbolleiste, Adressleiste | 24 bzw. 20 px, weiße Trennlinien, Adressfeld-Rahmen `#7A7AFF` bei 60 % |
| Registerkartenleiste | 26 px, Reiter 4 px oben gerundet, aktiver 2 px höher und ohne Unterkante |

Der Quellcode von Windows ist nicht öffentlich, und aus dem, was 2020 in Umlauf kam,
ist hier nichts abgeschrieben. Das Verhalten kommt aus den dokumentierten
Schnittstellen: `IContextMenu` für das Kontextmenü, `IShellItemImageFactory` für die
Symbole, `SHGetFileInfo` für die Typbezeichnungen.

## Bekannte Grenzen

Das hier ist ein Dateifenster, kein vollständiger Ersatz für den Explorer:

* Kein Ziehen und Ablegen.
* Kein Ausschneiden und Einfügen über die Zwischenablage – der Umweg führt über das
  echte Kontextmenü, das beides kann.
* Virtuelle Ordner außer „Arbeitsplatz" (Systemsteuerung, Netzwerkumgebung) werden an
  den Windows-Explorer weitergereicht.
* Die Bildlaufleisten sind die von WPF, nicht die von XP.
* Die Suche geht den Ordnerbaum selbst durch und benutzt den Windows-Suchindex nicht.
  Auf einer großen Platte dauert das entsprechend – dafür findet sie auch auf
  Netzlaufwerken und in allem, was gar nicht erfasst ist. Bei 10 000 Treffern hört sie
  auf, und Dateien über 16 MB werden nicht nach Text durchsucht.

## Fahrplan

* Zwischenablage und Ziehen und Ablegen
* Weitere Ansichten: Miniaturansicht, Liste, Symbole
* Bildlaufleisten und Fortschrittsdialoge im Stil der Epoche

## Lizenz

MIT, siehe [LICENSE](LICENSE).

---

### English, briefly

A Windows XP style file window for Windows 11, the third piece alongside RetroBar for
the taskbar and retro-menu-win11 for the start menu. Menu bar, toolbar with the green
arrows, address bar, the blue task pane with its three cards, and a status bar.
Navigation, tiles and details views, the real Explorer context menu, new folder,
rename and delete to the Recycle Bin. Tabs in the style of the old dialogs, each with
its own history, and a window that resizes from every edge and maximises to the work
area rather than over the taskbar. Its own search, too — the task pane becomes the
search panel, hits stream in with the folder they came from, and it walks the tree
itself rather than asking the Windows index. Extras can point Windows+E at this window
by way of one per-user registry entry, and take it back out again.

Sizes and colours are measured off a faithful recreation of the shell rather than
approximated — the title bar's thirteen gradient stops, the 180 pixel task pane with
its `#748AFF → #4057D3` background, the card headers at 23 pixels. It reads RetroBar's
settings so bar, menu and window share one theme, and retro-menu-win11 opens folders
here when it is installed. The folder pane on the left keeps every drive in sight the
way the Windows 11 navigation pane does, and a stick that is plugged in turns up on its
own. Two downloads, a setup and a portable zip, neither of which needs .NET or an
administrator; the setup carries the finished folder inside it so the installed copy
starts in 452 ms rather than the 672 ms a self-unpacking single file costs every time.
