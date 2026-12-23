# RavenBot build script (no .NET SDK required, uses the .NET Framework 4.x compiler)
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 [-GameDir "D:\SteamLibrary\steamapps\common\Ravenfield"]
param([string]$GameDir = "")

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [Text.Encoding]::UTF8

function Find-RavenfieldDir {
    $candidates = New-Object System.Collections.Generic.List[string]
    $steamRoots = New-Object System.Collections.Generic.List[string]

    try {
        $k = Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -ErrorAction Stop
        if ($k.SteamPath) { $steamRoots.Add(($k.SteamPath -replace '/', '\')) }
    } catch { }
    $steamRoots.Add("C:\Program Files (x86)\Steam")
    $steamRoots.Add("C:\Program Files\Steam")

    foreach ($root in ($steamRoots | Select-Object -Unique)) {
        $candidates.Add((Join-Path $root "steamapps\common\Ravenfield"))
        $vdf = Join-Path $root "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) {
            try {
                $text = Get-Content -Path $vdf -Raw -ErrorAction Stop
                foreach ($m in [regex]::Matches($text, '"path"\s+"([^"]+)"')) {
                    $lib = $m.Groups[1].Value -replace '\\\\', '\'
                    $candidates.Add((Join-Path $lib "steamapps\common\Ravenfield"))
                }
            } catch { }
        }
    }

    foreach ($drv in [System.IO.DriveInfo]::GetDrives()) {
        if (-not $drv.IsReady -or $drv.DriveType -ne 'Fixed') { continue }
        $r = $drv.RootDirectory.FullName
        $candidates.Add((Join-Path $r "SteamLibrary\steamapps\common\Ravenfield"))
        $candidates.Add((Join-Path $r "Steam\steamapps\common\Ravenfield"))
        $candidates.Add((Join-Path $r "SteamApps\common\Ravenfield"))
        $candidates.Add((Join-Path $r "Games\Steam\steamapps\common\Ravenfield"))
        $candidates.Add((Join-Path $r "Program Files (x86)\Steam\steamapps\common\Ravenfield"))
        $candidates.Add((Join-Path $r "Program Files\Steam\steamapps\common\Ravenfield"))
    }

    foreach ($c in $candidates) {
        if (Test-Path (Join-Path $c "ravenfield.exe")) { return $c }
    }
    return $null
}

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
if ($GameDir) {
    $Game = $GameDir.TrimEnd('\', '/')
} else {
    $Game = Find-RavenfieldDir
}
if (-not $Game -or -not (Test-Path (Join-Path $Game "ravenfield.exe"))) {
    throw "Ravenfield install not found. Pass -GameDir <folder containing ravenfield.exe>."
}

$Mng   = Join-Path $Game "ravenfield_Data\Managed"
$Core  = Join-Path $Game "BepInEx\core"
$Fw    = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$Csc   = Join-Path $Fw "csc.exe"

if (-not (Test-Path (Join-Path $Core "0Harmony.dll"))) {
    throw "BepInEx 5 (x64) not found in $Game\BepInEx\core. Install BepInEx 5 into the game first."
}

$Build = Join-Path $Root "build"
$Dist  = Join-Path $Root "dist"
New-Item -ItemType Directory -Force -Path $Build | Out-Null
New-Item -ItemType Directory -Force -Path $Dist  | Out-Null

Write-Host "[1/2] Building plugin RavenBot.dll ..."
$pluginRefs = @(
  "/r:$Core\BepInEx.dll",
  "/r:$Core\0Harmony.dll",
  "/r:$Fw\netstandard.dll",
  "/r:$Mng\UnityEngine.dll",
  "/r:$Mng\Assembly-CSharp.dll",
  "/r:$Mng\UnityEngine.CoreModule.dll",
  "/r:$Mng\UnityEngine.PhysicsModule.dll",
  "/r:$Mng\UnityEngine.IMGUIModule.dll",
  "/r:$Mng\UnityEngine.InputLegacyModule.dll",
  "/r:$Mng\UnityEngine.AnimationModule.dll",
  "/r:$Mng\UnityEngine.TextRenderingModule.dll",
  "/r:System.dll",
  "/r:System.Core.dll"
)
& $Csc /nologo /target:library /optimize+ /codepage:65001 `
  /out:"$Build\RavenBot.dll" $pluginRefs `
  (Join-Path $Root "src\RavenBot\RavenBot.cs") `
  (Join-Path $Root "src\RavenBot\AssemblyInfo.cs")
if ($LASTEXITCODE -ne 0) { throw "plugin build failed" }

Write-Host "[2/2] Building configurator EXE (plugin embedded) ..."
# Output name: RavenBot + Chinese for "settings program" + .exe (kept ASCII in this script to stay encoding-safe)
$ExeName = "RavenBot" + [char]0x8BBE + [char]0x7F6E + [char]0x7A0B + [char]0x5E8F + ".exe"
$TempExe = Join-Path $Build "RavenBotSetup.exe"
$exeRefs = @(
  "/r:System.dll",
  "/r:System.Core.dll",
  "/r:System.Windows.Forms.dll",
  "/r:System.Drawing.dll",
  "/r:System.Numerics.dll"
)
& $Csc /nologo /target:winexe /optimize+ /codepage:65001 `
  /out:"$TempExe" $exeRefs `
  /resource:"$Build\RavenBot.dll,RavenBot.Plugin.dll" `
  (Join-Path $Root "src\RavenBotConfigurator\Program.cs") `
  (Join-Path $Root "src\RavenBotConfigurator\Config.cs") `
  (Join-Path $Root "src\RavenBotConfigurator\MainForm.cs") `
  (Join-Path $Root "src\RavenBotConfigurator\AssemblyInfo.cs")
if ($LASTEXITCODE -ne 0) { throw "configurator build failed" }
Copy-Item $TempExe (Join-Path $Dist $ExeName) -Force

Get-Item "$Build\RavenBot.dll", (Join-Path $Dist $ExeName) | ForEach-Object {
    "{0}  {1:N0} bytes" -f $_.FullName, $_.Length
}
Write-Host "Done."
