# Runs the tests, builds Emby.SeasonalLibraryArt.dll and puts it in .\dist
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

dotnet test (Join-Path $root 'tests\SeasonalLibraryArt.Tests\SeasonalLibraryArt.Tests.csproj') -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }

dotnet build (Join-Path $root 'src\SeasonalLibraryArt\SeasonalLibraryArt.csproj') -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
Copy-Item (Join-Path $root 'src\SeasonalLibraryArt\bin\Release\netstandard2.0\Emby.SeasonalLibraryArt.dll') $dist -Force
Write-Host "Done: $dist\Emby.SeasonalLibraryArt.dll"
