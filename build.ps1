# Builds ProfessorMod.dll with the C# compiler that ships with Windows (.NET Framework 4),
# against the game's own .NET 3.5 Mono libraries. No .NET SDK is needed.
#
#   .\build.ps1 -GamePath "C:\...\steamapps\common\For The King"
#
# -GamePath defaults to two folders up (the layout <game>\ModSource\ProfessorMod).
# The game folder must already have BepInEx 5 installed.
# The DLL is written to .\bin\ and copied to <game>\BepInEx\plugins\ProfessorMod\.
param(
    [string]$GamePath = (Join-Path $PSScriptRoot '..\..'),
    [switch]$NoInstall
)
$ErrorActionPreference = 'Stop'
$game    = (Resolve-Path $GamePath).Path
$managed = Join-Path $game 'FTK_Data\Managed'
$core    = Join-Path $game 'BepInEx\core'
$csc     = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path "$managed\Assembly-CSharp.dll")) { throw "Can't find For The King in '$game'. Pass -GamePath." }
if (-not (Test-Path "$core\BepInEx.dll")) { throw "BepInEx is not installed in '$game'." }

$binDir = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force $binDir | Out-Null

$refs = @(
    "$managed\mscorlib.dll", "$managed\System.dll", "$managed\System.Core.dll",
    "$managed\UnityEngine.dll", "$managed\UnityEngine.CoreModule.dll", "$managed\UnityEngine.UI.dll",
    "$managed\Assembly-CSharp.dll", "$managed\Assembly-CSharp-firstpass.dll",
    "$core\BepInEx.dll", "$core\0Harmony.dll"
) | ForEach-Object { "/reference:`"$_`"" }

& $csc /nologo /noconfig /nostdlib+ /target:library /optimize+ /langversion:5 `
    "/out:$binDir\ProfessorMod.dll" @refs (Join-Path $PSScriptRoot 'ProfessorMod.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
Write-Host "Built $binDir\ProfessorMod.dll"

if (-not $NoInstall) {
    $outDir = Join-Path $game 'BepInEx\plugins\ProfessorMod'
    New-Item -ItemType Directory -Force $outDir | Out-Null
    Copy-Item "$binDir\ProfessorMod.dll" $outDir -Force
    Write-Host "Installed to $outDir"
}
