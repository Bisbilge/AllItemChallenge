# Builds All Items Challenge for plain Terraria 1.4.5+ into Vanilla\dist. Needs the .NET 8 SDK and an installed Terraria.
param([string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Terraria')
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'Vanilla'
$game = Join-Path $GameDir 'Terraria.exe'
if (-not (Test-Path $game)) { throw "Terraria.exe not found in $GameDir. Pass the right folder with -GameDir." }

# The compiler needs two libraries that Terraria carries inside its executable. They stay on this computer.
$lib = Join-Path $project 'obj\lib'
New-Item -ItemType Directory -Force $lib | Out-Null
$assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($game)
foreach ($name in 'ReLogic', 'Newtonsoft.Json') {
    $resource = $assembly.GetManifestResourceNames() | Where-Object { $_.EndsWith(".$name.dll") } | Select-Object -First 1
    $stream = $assembly.GetManifestResourceStream($resource)
    $file = [IO.File]::Create((Join-Path $lib "$name.dll"))
    $stream.CopyTo($file); $file.Close(); $stream.Close()
}

$dist = Join-Path $project 'dist'
dotnet build (Join-Path $project 'AllItemsChallenge.csproj') -c Release -v q --nologo -o $dist "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'BUILD FAILED' }

# Like Terraria.exe itself: let the 32-bit game use up to 4 GB of memory.
$exe = Join-Path $dist 'AllItemsChallenge.exe'
$bytes = [IO.File]::ReadAllBytes($exe)
$flags = [BitConverter]::ToInt32($bytes, 60) + 22
$bytes[$flags] = $bytes[$flags] -bor 0x20
[IO.File]::WriteAllBytes($exe, $bytes)
Write-Host "Done: $exe" -ForegroundColor Green
