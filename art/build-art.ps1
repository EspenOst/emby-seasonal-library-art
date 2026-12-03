# Renders art/thumb.svg to src/SeasonalLibraryArt/Resources/thumb.png (the plugin's picture in Emby).
#
# Run:  powershell -ExecutionPolicy Bypass -File art\build-art.ps1
# Needs Microsoft Edge, used headless to turn the SVG into a PNG.

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$svg = Join-Path $PSScriptRoot 'thumb.svg'
$resDir = Join-Path $root 'src\SeasonalLibraryArt\Resources'
$png = Join-Path $resDir 'thumb.png'
New-Item -ItemType Directory -Force $resDir | Out-Null

$edge = @(
    "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge was not found.' }

$profileDir = Join-Path $env:TEMP ('sla-art-' + [guid]::NewGuid().ToString('N'))
if (Test-Path $png) { Remove-Item $png -Force }

$uri = ([System.Uri]$svg).AbsoluteUri
$process = Start-Process -FilePath $edge -PassThru -WindowStyle Hidden -ArgumentList @(
    '--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1',
    "--user-data-dir=$profileDir", '--window-size=1280,720', "--screenshot=$png", $uri)

# Headless Edge writes the screenshot but does not always exit on its own.
$deadline = (Get-Date).AddSeconds(30)
while (-not (Test-Path $png) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 300 }
Start-Sleep -Milliseconds 500
if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue }
Get-CimInstance Win32_Process -Filter "Name='msedge.exe'" |
    Where-Object { $_.CommandLine -like "*$profileDir*" } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
Remove-Item -Recurse -Force $profileDir -ErrorAction SilentlyContinue

if (-not (Test-Path $png)) { throw 'Edge did not produce a screenshot.' }
Write-Host "Done: $png"
