# Sync the non-redistributable reference DLLs required to build DMSNF.
#
# These DLLs come from the developer's own licensed RimWorld 1.7 installation
# and from the Harmony Steam Workshop mod. They are ignored by Git and must
# never be committed or published. See Source/DMSNF/README_build.md for the
# source and licence of each file.
#
# Fortified Features Framework is not bundled. This script only locates the
# locally installed AOBA.Framework mod and writes its DLL path to the
# gitignored Source/DMSNF/Fortified.local.props for an external build
# reference. Fortified.dll is never copied into Libs or Git.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1
#   powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1 -RimWorldDir "D:\Steam\steamapps\common\RimWorld"
#   powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1 -HarmonyModDir "D:\...\2009463077" -FortifiedModDir "D:\...\3498575851"
#
# Optional environment variables:
#   RIMWORLD_DIR, RIMWORLD_WORKSHOP_DIR, RIMWORLD_HARMONY_DIR, RIMWORLD_FORTIFIED_DIR
param(
    [string]$RimWorldDir = $env:RIMWORLD_DIR,
    [string]$WorkshopDir = $env:RIMWORLD_WORKSHOP_DIR,
    [string]$HarmonyModDir = $env:RIMWORLD_HARMONY_DIR,
    [string]$FortifiedModDir = $env:RIMWORLD_FORTIFIED_DIR
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

function Resolve-DependencyDirectory {
    param(
        [string[]]$Candidates,
        [string]$Description
    )
    foreach ($candidate in $Candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate -PathType Container)) {
            return (Resolve-Path -LiteralPath $candidate).Path
        }
    }
    throw "找不到$Description。请通过参数或环境变量显式指定。"
}

if (-not $RimWorldDir) {
    $gameCandidates = @()
    $programFilesX86 = [Environment]::GetEnvironmentVariable("ProgramFiles(x86)")
    if ($programFilesX86) {
        $gameCandidates += Join-Path $programFilesX86 "Steam\steamapps\common\RimWorld"
    }
    if ($env:ProgramFiles) {
        $gameCandidates += Join-Path $env:ProgramFiles "Steam\steamapps\common\RimWorld"
    }
    $gameCandidates += "C:\Steam\steamapps\common\RimWorld", "D:\Steam\steamapps\common\RimWorld"
    $RimWorldDir = Resolve-DependencyDirectory -Candidates $gameCandidates -Description " RimWorld 安装目录"
}
else {
    $RimWorldDir = Resolve-DependencyDirectory -Candidates @($RimWorldDir) -Description " RimWorld 安装目录"
}

if (-not $WorkshopDir) {
    $steamAppsDir = Split-Path (Split-Path $RimWorldDir -Parent) -Parent
    $WorkshopDir = Join-Path $steamAppsDir "workshop\content\294100"
}
$WorkshopDir = Resolve-DependencyDirectory -Candidates @($WorkshopDir) -Description " RimWorld 创意工坊目录（294100）"

if (-not $HarmonyModDir) {
    $HarmonyModDir = Join-Path $WorkshopDir "2009463077"
}
if (-not $FortifiedModDir) {
    $FortifiedModDir = Join-Path $WorkshopDir "3498575851"
}
$HarmonyModDir = Resolve-DependencyDirectory -Candidates @($HarmonyModDir) -Description " Harmony 创意工坊模组目录（2009463077）"
$FortifiedModDir = Resolve-DependencyDirectory -Candidates @($FortifiedModDir) -Description " 外部 Fortified Features Framework 模组目录（3498575851）"

$libsRoot = Join-Path $root "Source\DMSNF\Libs"
$items = @(
    [pscustomobject]@{
        Label  = "RimWorld/Assembly-CSharp"
        Source = Join-Path $RimWorldDir "Assembly-CSharp.dll"
        Dest   = Join-Path $libsRoot "RimWorld\Assembly-CSharp.dll"
    }
    [pscustomobject]@{
        Label  = "UnityStubs/UnityStubs"
        Source = Join-Path $RimWorldDir "UnityStubs.dll"
        Dest   = Join-Path $libsRoot "UnityStubs\UnityStubs.dll"
    }
    [pscustomobject]@{
        Label  = "Waylith/Waylith"
        Source = Join-Path $RimWorldDir "Waylith.dll"
        Dest   = Join-Path $libsRoot "Waylith\Waylith.dll"
    }
    [pscustomobject]@{
        Label  = "Waylith/Waylith.UnityCompat"
        Source = Join-Path $RimWorldDir "Waylith.UnityCompat.dll"
        Dest   = Join-Path $libsRoot "Waylith\Waylith.UnityCompat.dll"
    }
    [pscustomobject]@{
        Label  = "0Harmony/0Harmony"
        Source = Join-Path $HarmonyModDir "1.7\Assemblies\0Harmony.dll"
        Dest   = Join-Path $libsRoot "0Harmony\0Harmony.dll"
    }
)

foreach ($item in $items) {
    if (-not (Test-Path -LiteralPath $item.Source -PathType Leaf)) {
        throw "缺少 $($item.Label)：$($item.Source)。请确认已安装 RimWorld 1.7，并订阅对应 1.7 版本的 Harmony。"
    }
}

Write-Host "RimWorld: $RimWorldDir"
Write-Host "Workshop: $WorkshopDir"
foreach ($item in $items) {
    $destDir = Split-Path -Parent $item.Dest
    New-Item -ItemType Directory -Force -Path $destDir | Out-Null
    Copy-Item -LiteralPath $item.Source -Destination $item.Dest -Force
    $version = [System.Reflection.AssemblyName]::GetAssemblyName($item.Dest).Version
    $hash = (Get-FileHash -LiteralPath $item.Dest -Algorithm SHA256).Hash.Substring(0, 12)
    Write-Host ("  {0,-28} version={1} sha256={2}..." -f $item.Label, $version, $hash)
}

# Fortified is an external prerequisite, not a vendored library.
$fortifiedDll = Join-Path $FortifiedModDir "1.7\Assemblies\Fortified.dll"
if (-not (Test-Path -LiteralPath $fortifiedDll -PathType Leaf)) {
    throw "缺少外部 Fortified 依赖：$fortifiedDll。请确认已订阅 Fortified Features Framework 1.7；该 DLL 不会复制到 Libs。"
}

$legacyFortifiedDll = Join-Path $libsRoot "Fortified\Fortified.dll"
if (Test-Path -LiteralPath $legacyFortifiedDll) {
    Remove-Item -LiteralPath $legacyFortifiedDll -Force
    Write-Host "已移除旧的 Libs/Fortified/Fortified.dll（Fortified 不再内置）。"
}

$fortifiedPropsPath = Join-Path $root "Source\DMSNF\Fortified.local.props"
$escapedFortifiedDll = [System.Security.SecurityElement]::Escape($fortifiedDll)
$fortifiedProps = @"
<Project>
  <PropertyGroup>
    <FortifiedReferencePath>$escapedFortifiedDll</FortifiedReferencePath>
  </PropertyGroup>
</Project>
"@
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($fortifiedPropsPath, $fortifiedProps, $utf8NoBom)
Write-Host "Fortified 外部引用（不复制 DLL）：$fortifiedDll"
Write-Host "  -> $fortifiedPropsPath"

Write-Host "已同步到 Source/DMSNF/Libs（该目录下的 DLL 已被 .gitignore 忽略，请勿提交）。"
