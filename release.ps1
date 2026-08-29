<#
    Builds the release files and their checksums.

      XpExplorer-Setup-x64.exe     one file, needs nothing installed. It carries the
                                   finished program folder inside it and lays that
                                   down in %LocalAppData%\Programs\XpExplorer.
      XpExplorer-portable-x64.zip  the same folder, to unpack wherever you like.

    Why a folder and not one packed file: a packed one unpacks itself on every start,
    which costs about 220 ms each time and several seconds on the very first run.
    Measured on this machine, 456 ms as a folder against 672 ms packed.

    -Publish additionally creates the GitHub release and uploads both, with the
    checksums in the notes.
#>
param(
    [switch]$Publish,
    [string]$Tag
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
$projectDir = Join-Path $root 'src\XpExplorer'
$project = Join-Path $projectDir 'XpExplorer.csproj'
$payload = Join-Path $projectDir 'payload.zip'
$out = Join-Path $root 'release'
$work = Join-Path $out 'work'

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
if (Test-Path $payload) { Remove-Item $payload -Force }
New-Item -ItemType Directory -Force -Path $out, $work | Out-Null

$version = ([xml](Get-Content $project)).Project.PropertyGroup.Version | Where-Object { $_ }
if (-not $Tag) { $Tag = "v$version" }
Write-Host "Version $version, Tag $Tag"

# ---------------------------------------------------------------- 1. the program
Write-Host '  dotnet publish (Programmordner)'
$appDir = Join-Path $work 'app'
& dotnet publish $project -c Release -r win-x64 -o $appDir `
    -p:PublishSingleFile=false -p:DebugType=none --self-contained true -v q --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'publish failed' }

# ---------------------------------------------------------------- 2. portable
$portable = Join-Path $out 'XpExplorer-portable-x64.zip'
Copy-Item (Join-Path $root 'README.md') $appDir -Force
Copy-Item (Join-Path $root 'LICENSE') $appDir -Force
Compress-Archive -Path (Join-Path $appDir '*') -DestinationPath $portable -Force
Write-Host '  portable gepackt'

# ---------------------------------------------------------------- 3. setup
# The setup gets the very same folder as an embedded resource.
Compress-Archive -Path (Join-Path $appDir '*') -DestinationPath $payload -Force
Write-Host '  dotnet publish (Setup mit Nutzlast)'
$setupDir = Join-Path $work 'setup'
try {
    & dotnet publish $project -c Release -r win-x64 -o $setupDir `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true -p:DebugType=none `
        --self-contained true -v q --nologo | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'setup publish failed' }
}
finally {
    Remove-Item $payload -Force -ErrorAction SilentlyContinue
}

$setup = Join-Path $out 'XpExplorer-Setup-x64.exe'
Copy-Item (Join-Path $setupDir 'XpExplorer.exe') $setup -Force

Remove-Item $work -Recurse -Force

# ---------------------------------------------------------------- 4. checksums
$lines = @()
foreach ($file in @($setup, $portable)) {
    $hash = (Get-FileHash $file -Algorithm SHA256).Hash.ToLower()
    $size = [math]::Round((Get-Item $file).Length / 1MB, 1)
    $lines += "$hash  $(Split-Path $file -Leaf)"
    Write-Host ("  {0,-32} {1,6} MB  {2}" -f (Split-Path $file -Leaf), $size, $hash)
}
$sums = Join-Path $out 'SHA256SUMS.txt'
Set-Content -Path $sums -Value $lines -Encoding ASCII

if (-not $Publish) {
    Write-Host ''
    Write-Host "Fertig in $out. Mit -Publish wird daraus eine GitHub-Ausgabe."
    return
}

$fence = [string][char]96 * 3
$notes = @"
XP Explorer $version

Ein Dateifenster im Stil von Windows XP fuer Windows 11, passend zu
[RetroBar](https://github.com/dremin/RetroBar) und
[retro-menu-win11](https://github.com/glappa/retro-menu-win11).

**Welche Datei?**

| Datei | Fuer wen |
| --- | --- |
| XpExplorer-Setup-x64.exe | Der uebliche Weg. Doppelklick, fertig. Legt das Programm in ``%LocalAppData%\Programs\XpExplorer``, auf Wunsch mit Verknuepfung und Windows+E. Setzt nichts voraus, kein Administrator. |
| XpExplorer-portable-x64.zip | Auspacken und starten. Aendert nichts am System. |

Beide enthalten dieselben Dateien; das Setup traegt den Ordner nur in sich. Deshalb
startet auch die eingerichtete Fassung in rund 450 ms statt der 670 ms, die eine
gepackte Einzeldatei jedes Mal zum Auspacken braucht.

Deinstalliert wird ueber die Programmliste von Windows oder mit
``XpExplorer.exe --uninstall``. Die Einstellungen liegen in ``%AppData%\XpExplorerWin11``
und bleiben dabei erhalten.

**Pruefsummen (SHA-256)**

$fence
$($lines -join [Environment]::NewLine)
$fence

Nachrechnen mit:

$fence
Get-FileHash .\XpExplorer-Setup-x64.exe -Algorithm SHA256
$fence
"@

$notesFile = Join-Path $out 'notes.md'
Set-Content -Path $notesFile -Value $notes -Encoding UTF8

Write-Host "Lege GitHub-Ausgabe $Tag an..."
& gh release create $Tag $setup $portable $sums --title "XP Explorer $version" --notes-file $notesFile
if ($LASTEXITCODE -ne 0) { throw 'gh release create failed' }
Write-Host 'Veroeffentlicht.'
