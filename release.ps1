<#
    Builds the release files and their checksums.

      XpExplorer-x64.exe           self contained, one file, needs nothing installed
      XpExplorer-portable-x64.zip  framework dependent, needs the .NET 8 Desktop Runtime

    -Publish additionally creates the GitHub release and uploads both, with the
    checksums in the notes.
#>
param(
    [switch]$Publish,
    [string]$Tag
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
$project = Join-Path $root 'src\XpExplorer\XpExplorer.csproj'
$out = Join-Path $root 'release'
$work = Join-Path $out 'work'

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force -Path $out, $work | Out-Null

$version = ([xml](Get-Content $project)).Project.PropertyGroup.Version | Where-Object { $_ }
if (-not $Tag) { $Tag = "v$version" }
Write-Host "Version $version, Tag $Tag"

function Publish-Variant([string]$name, [bool]$selfContained) {
    $dir = Join-Path $work $name
    $arguments = @(
        'publish', $project, '-c', 'Release', '-r', 'win-x64', '-o', $dir,
        '-p:PublishSingleFile=true',
        '-p:IncludeNativeLibrariesForSelfExtract=true',
        '-p:DebugType=none',
        '--self-contained', $(if ($selfContained) { 'true' } else { 'false' })
    )
    # compression only applies to a self contained bundle
    if ($selfContained) { $arguments += '-p:EnableCompressionInSingleFile=true' }
    Write-Host "  dotnet publish ($name)"
    & dotnet @arguments | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "publish failed for $name" }
    return (Join-Path $dir 'XpExplorer.exe')
}

$standaloneSource = Publish-Variant 'standalone' $true
$standalone = Join-Path $out 'XpExplorer-x64.exe'
Copy-Item $standaloneSource $standalone -Force

$portableSource = Publish-Variant 'portable' $false
$portableDir = Join-Path $work 'portable-zip'
New-Item -ItemType Directory -Force -Path $portableDir | Out-Null
Copy-Item $portableSource (Join-Path $portableDir 'XpExplorer.exe') -Force
Copy-Item (Join-Path $root 'README.md') $portableDir -Force
Copy-Item (Join-Path $root 'LICENSE') $portableDir -Force
$portable = Join-Path $out 'XpExplorer-portable-x64.zip'
Compress-Archive -Path (Join-Path $portableDir '*') -DestinationPath $portable -Force

Remove-Item $work -Recurse -Force

$lines = @()
foreach ($file in @($standalone, $portable)) {
    $hash = (Get-FileHash $file -Algorithm SHA256).Hash.ToLower()
    $size = [math]::Round((Get-Item $file).Length / 1MB, 1)
    $lines += "$hash  $(Split-Path $file -Leaf)"
    Write-Host ("  {0,-30} {1,6} MB  {2}" -f (Split-Path $file -Leaf), $size, $hash)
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
| XpExplorer-x64.exe | Der uebliche Weg. Eine Datei, bringt alles mit, setzt nichts voraus. |
| XpExplorer-portable-x64.zip | Kleiner, braucht das [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0). |

Nichts wird installiert und nichts am System veraendert; die Einstellungen liegen in
%AppData%\XpExplorerWin11.

**Pruefsummen (SHA-256)**

$fence
$($lines -join [Environment]::NewLine)
$fence

Nachrechnen mit:

$fence
Get-FileHash .\XpExplorer-x64.exe -Algorithm SHA256
$fence
"@

$notesFile = Join-Path $out 'notes.md'
Set-Content -Path $notesFile -Value $notes -Encoding UTF8

Write-Host "Lege GitHub-Ausgabe $Tag an..."
& gh release create $Tag $standalone $portable $sums --title "XP Explorer $version" --notes-file $notesFile
if ($LASTEXITCODE -ne 0) { throw 'gh release create failed' }
Write-Host 'Veroeffentlicht.'
