# Builds AllItemsChallenge and installs it into tModLoader's Mods folder. Close tModLoader first.
$ErrorActionPreference = 'Stop'
$tml = 'C:\Program Files (x86)\Steam\steamapps\common\tModLoader'
$dotnet = Join-Path $tml 'dotnet\dotnet.exe'
if (-not (Test-Path $dotnet)) {
    # tModLoader unpacks its bundled .NET on first launch; until then use a temporary copy.
    $temp = Join-Path $env:TEMP 'AllItemsChallenge-dotnet'
    $dotnet = Join-Path $temp 'dotnet.exe'
    if (-not (Test-Path $dotnet)) {
        $zip = Get-ChildItem (Join-Path $tml 'LaunchUtils') -Filter 'dotnet-runtime-*-win-x64.zip' | Select-Object -First 1
        Expand-Archive $zip.FullName $temp -Force
    }
}
Push-Location $tml
try {
    & $dotnet tModLoader.dll -server -build (Join-Path $PSScriptRoot 'AllItemsChallenge') |
        Where-Object { $_ -match 'error|Compilation finished' -and $_ -notmatch 'CS1701' }
    $code = $LASTEXITCODE
} finally { Pop-Location }
if ($code -ne 0) { Write-Host 'BUILD FAILED' -ForegroundColor Red; exit 1 }
Write-Host 'Done. Enable "All Items Challenge" under Workshop > Manage Mods.' -ForegroundColor Green
