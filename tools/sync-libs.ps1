# Sync the non-redistributable reference DLLs required to build DMSNF.
#
# These DLLs come from the developer's own licensed RimWorld 1.7 installation
# and from the Harmony Steam Workshop mod. They are ignored by Git and must
# never be committed or published. See Source/DMSNF/README_build.md for the
# source and licence of each file.
#
# The expected versions and SHA256 hashes live in tools/rimworld-baseline.json.
# Nothing is copied unless every dependency matches that baseline.
#
# Fortified Features Framework is not bundled. This script only locates the
# locally installed AOBA.Framework mod and writes its DLL path to the
# gitignored Source/DMSNF/Fortified.local.props for an external build
# reference. Fortified.dll is never copied into Libs or Git.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1
#   powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1 -VerifyOnly
#   powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1 -RimWorldDir "D:\Steam\steamapps\common\RimWorld"
#   powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1 -HarmonyModDir "D:\...\2009463077" -FortifiedModDir "D:\...\3498575851"
#
# Optional environment variables:
#   RIMWORLD_DIR, RIMWORLD_WORKSHOP_DIR, RIMWORLD_HARMONY_DIR, RIMWORLD_FORTIFIED_DIR
param(
    [string]$RimWorldDir = $env:RIMWORLD_DIR,
    [string]$WorkshopDir = $env:RIMWORLD_WORKSHOP_DIR,
    [string]$HarmonyModDir = $env:RIMWORLD_HARMONY_DIR,
    [string]$FortifiedModDir = $env:RIMWORLD_FORTIFIED_DIR,
    [switch]$VerifyOnly
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$baselinePath = Join-Path $root "tools\rimworld-baseline.json"
$libsRoot = Join-Path $root "Source\DMSNF\Libs"
$fortifiedPropsPath = Join-Path $root "Source\DMSNF\Fortified.local.props"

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

function Get-BaselineValue {
    param(
        $Object,
        [string]$Name,
        [string]$Scope
    )
    if ($null -eq $Object) {
        throw "基线文件格式错误：缺少 $Scope。"
    }
    $property = $Object.PSObject.Properties[$Name]
    if ($null -eq $property -or $null -eq $property.Value -or ([string]$property.Value).Length -eq 0) {
        throw "基线文件格式错误：$Scope 缺少字段 '$Name'。"
    }
    return [string]$property.Value
}

function Get-FileSha256 {
    param([string]$Path)
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Test-FileAgainstBaseline {
    param(
        [string]$Label,
        [string]$Path,
        [string]$ExpectedFileVersion,
        [string]$ExpectedProductVersion,
        [string]$ExpectedSha256,
        [System.Collections.Generic.List[string]]$Issues
    )
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        $Issues.Add("$Label 文件不存在：$Path")
        return
    }

    $item = Get-Item -LiteralPath $Path
    $actualFileVersion = $item.VersionInfo.FileVersion
    $actualProductVersion = $item.VersionInfo.ProductVersion
    $actualSha256 = Get-FileSha256 -Path $Path

    if ($ExpectedFileVersion -and $actualFileVersion -ne $ExpectedFileVersion) {
        $Issues.Add("$Label FileVersion 期望 $ExpectedFileVersion，实际 $actualFileVersion（$Path）")
    }
    if ($ExpectedProductVersion -and $actualProductVersion -ne $ExpectedProductVersion) {
        $Issues.Add("$Label ProductVersion 期望 $ExpectedProductVersion，实际 $actualProductVersion（$Path）")
    }
    if ($ExpectedSha256 -and $actualSha256 -ne $ExpectedSha256.ToLowerInvariant()) {
        $Issues.Add("$Label SHA256 期望 $ExpectedSha256，实际 $actualSha256（$Path）")
    }
}

function Stop-WithIssues {
    param(
        [System.Collections.Generic.List[string]]$Issues,
        [string]$Hint
    )
    Write-Host "依赖基线校验失败：" -ForegroundColor Red
    foreach ($issue in $Issues) {
        Write-Host "  - $issue" -ForegroundColor Red
    }
    Write-Host ""
    Write-Host $Hint -ForegroundColor Yellow
    Write-Host "本机游戏已更新，需要更新基线并重建 DLL：修改 tools/rimworld-baseline.json 与相关文档后，运行 tools/sync-libs.ps1、tools/rebuild-dll.ps1，并提交新的 Assemblies/DMSNF.dll。" -ForegroundColor Yellow
    $summary = ($Issues | ForEach-Object { $_.TrimEnd("。") }) -join "；"
    throw ("依赖基线校验失败：$summary。本机游戏已更新，需要更新基线并重建 DLL。")
}

if (-not (Test-Path -LiteralPath $baselinePath -PathType Leaf)) {
    throw "缺少依赖基线文件：$baselinePath"
}

try {
    $baseline = Get-Content -LiteralPath $baselinePath -Raw -Encoding UTF8 | ConvertFrom-Json
}
catch {
    throw "无法解析依赖基线文件 $baselinePath：$($_.Exception.Message)"
}

$schemaVersion = Get-BaselineValue -Object $baseline -Name "schemaVersion" -Scope "根节点"
if ($schemaVersion -ne "1") {
    throw "不支持的依赖基线 schemaVersion=$schemaVersion（当前仅支持 1）。"
}
$rimworldVersion = Get-BaselineValue -Object $baseline -Name "rimworldVersion" -Scope "根节点"

$gameDestinations = @{
    "Assembly-CSharp.dll"       = "RimWorld\Assembly-CSharp.dll"
    "UnityStubs.dll"            = "UnityStubs\UnityStubs.dll"
    "Waylith.dll"               = "Waylith\Waylith.dll"
    "Waylith.UnityCompat.dll"   = "Waylith\Waylith.UnityCompat.dll"
}

# Resolve all dependency roots before doing any work.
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

$harmonyDll = Join-Path $HarmonyModDir "1.7\Assemblies\0Harmony.dll"
$harmonyAbout = Join-Path $HarmonyModDir "About\About.xml"
$harmonyDestinationPath = Join-Path $libsRoot "0Harmony\0Harmony.dll"
$fortifiedDll = Join-Path $FortifiedModDir "1.7\Assemblies\Fortified.dll"

$gameSpecs = @()
$seenGameFiles = @{}
$gameEntries = @($baseline.gameAssemblies)
if ($gameEntries.Count -eq 0) {
    throw "基线文件格式错误：gameAssemblies 为空。"
}
foreach ($entry in $gameEntries) {
    $fileName = Get-BaselineValue -Object $entry -Name "fileName" -Scope "gameAssemblies[]"
    if (-not $gameDestinations.ContainsKey($fileName)) {
        throw "基线文件格式错误：gameAssemblies 含未知游戏程序集 '$fileName'。"
    }
    if ($seenGameFiles.ContainsKey($fileName)) {
        throw "基线文件格式错误：gameAssemblies 重复列出 '$fileName'。"
    }
    $seenGameFiles[$fileName] = $true

    $fileVersion = Get-BaselineValue -Object $entry -Name "fileVersion" -Scope "gameAssemblies[$fileName]"
    $productVersion = Get-BaselineValue -Object $entry -Name "productVersion" -Scope "gameAssemblies[$fileName]"
    $sha256 = Get-BaselineValue -Object $entry -Name "sha256" -Scope "gameAssemblies[$fileName]"

    $gameSpecs += [pscustomobject]@{
        fileName        = $fileName
        sourcePath      = Join-Path $RimWorldDir $fileName
        destinationRel  = $gameDestinations[$fileName]
        destinationPath = Join-Path $libsRoot $gameDestinations[$fileName]
        fileVersion     = $fileVersion
        productVersion  = $productVersion
        sha256          = $sha256
    }
}
if ($gameSpecs.Count -ne $gameDestinations.Count) {
    throw "基线文件格式错误：gameAssemblies 应包含 $($gameDestinations.Count) 个程序集，实际 $($gameSpecs.Count) 个。"
}

$harmonySpec = [pscustomobject]@{
    modVersion      = Get-BaselineValue -Object $baseline.harmony -Name "modVersion" -Scope "harmony"
    assemblyVersion = Get-BaselineValue -Object $baseline.harmony -Name "assemblyVersion" -Scope "harmony"
    fileVersion     = Get-BaselineValue -Object $baseline.harmony -Name "fileVersion" -Scope "harmony"
    productVersion  = Get-BaselineValue -Object $baseline.harmony -Name "productVersion" -Scope "harmony"
    sha256          = Get-BaselineValue -Object $baseline.harmony -Name "sha256" -Scope "harmony"
}

$fortifiedSpec = [pscustomobject]@{
    fileVersion    = Get-BaselineValue -Object $baseline.fortified -Name "fileVersion" -Scope "fortified"
    productVersion = Get-BaselineValue -Object $baseline.fortified -Name "productVersion" -Scope "fortified"
    sha256         = Get-BaselineValue -Object $baseline.fortified -Name "sha256" -Scope "fortified"
}

$issues = New-Object System.Collections.Generic.List[string]

# Compare every dependency against the baseline before copying anything.
$versionPath = Join-Path $RimWorldDir "Version.txt"
if (-not (Test-Path -LiteralPath $versionPath -PathType Leaf)) {
    $issues.Add("RimWorld Version.txt 不存在：$versionPath")
}
else {
    $actualVersion = ((Get-Content -LiteralPath $versionPath -TotalCount 1) -join "").Trim()
    if ($actualVersion -ne $rimworldVersion) {
        $issues.Add("RimWorld Version.txt 期望 '$rimworldVersion'，实际 '$actualVersion'（$versionPath）")
    }
}

foreach ($spec in $gameSpecs) {
    Test-FileAgainstBaseline -Label "游戏程序集 $($spec.fileName)" -Path $spec.sourcePath `
        -ExpectedFileVersion $spec.fileVersion -ExpectedProductVersion $spec.productVersion `
        -ExpectedSha256 $spec.sha256 -Issues $issues
}

if (-not (Test-Path -LiteralPath $harmonyAbout -PathType Leaf)) {
    $issues.Add("Harmony About.xml 不存在：$harmonyAbout")
}
else {
    $aboutText = Get-Content -LiteralPath $harmonyAbout -Raw -Encoding UTF8
    $modVersionMatch = [regex]::Match($aboutText, "<modVersion[^>]*>([^<]+)</modVersion>")
    if (-not $modVersionMatch.Success) {
        $issues.Add("Harmony About.xml 未找到 modVersion：$harmonyAbout")
    }
    else {
        $actualHarmonyModVersion = $modVersionMatch.Groups[1].Value.Trim()
        if ($actualHarmonyModVersion -ne $harmonySpec.modVersion) {
            $issues.Add("Harmony 模组版本期望 $($harmonySpec.modVersion)，实际 $actualHarmonyModVersion（$harmonyAbout）")
        }
    }
}

Test-FileAgainstBaseline -Label "Harmony 程序集 0Harmony.dll" -Path $harmonyDll `
    -ExpectedFileVersion $harmonySpec.fileVersion -ExpectedProductVersion $harmonySpec.productVersion `
    -ExpectedSha256 $harmonySpec.sha256 -Issues $issues

if (Test-Path -LiteralPath $harmonyDll -PathType Leaf) {
    try {
        $actualAssemblyVersion = [System.Reflection.AssemblyName]::GetAssemblyName($harmonyDll).Version.ToString()
        if ($actualAssemblyVersion -ne $harmonySpec.assemblyVersion) {
            $issues.Add("Harmony 程序集版本期望 $($harmonySpec.assemblyVersion)，实际 $actualAssemblyVersion（$harmonyDll）")
        }
    }
    catch {
        $issues.Add("无法读取 Harmony 程序集版本：$harmonyDll（$($_.Exception.Message)）")
    }
}

Test-FileAgainstBaseline -Label "Fortified 程序集 Fortified.dll" -Path $fortifiedDll `
    -ExpectedFileVersion $fortifiedSpec.fileVersion -ExpectedProductVersion $fortifiedSpec.productVersion `
    -ExpectedSha256 $fortifiedSpec.sha256 -Issues $issues

if ($issues.Count -gt 0) {
    Stop-WithIssues -Issues $issues -Hint "本机依赖与基线不一致；本次未复制或修改任何 Libs/外部引用文件。"
}

if ($VerifyOnly) {
    # Verify that the build actually sees the same baseline: Libs/ and the
    # Fortified reference that MSBuild will resolve.
    foreach ($spec in $gameSpecs) {
        Test-FileAgainstBaseline -Label "Libs 中的 $($spec.fileName)" -Path $spec.destinationPath `
            -ExpectedFileVersion $spec.fileVersion -ExpectedProductVersion $spec.productVersion `
            -ExpectedSha256 $spec.sha256 -Issues $issues
    }
    Test-FileAgainstBaseline -Label "Libs 中的 0Harmony.dll" -Path $harmonyDestinationPath `
        -ExpectedFileVersion $harmonySpec.fileVersion -ExpectedProductVersion $harmonySpec.productVersion `
        -ExpectedSha256 $harmonySpec.sha256 -Issues $issues

    $fortifiedReferencePath = $null
    if ($env:RIMWORLD_FORTIFIED_DLL) {
        $fortifiedReferencePath = $env:RIMWORLD_FORTIFIED_DLL.Trim('"')
    }
    elseif (Test-Path -LiteralPath $fortifiedPropsPath -PathType Leaf) {
        try {
            $propsXml = New-Object System.Xml.XmlDocument
            $propsXml.Load($fortifiedPropsPath)
            $node = $propsXml.SelectSingleNode("/Project/PropertyGroup/FortifiedReferencePath")
            if ($node -and $node.InnerText.Trim().Length -gt 0) {
                $fortifiedReferencePath = $node.InnerText.Trim()
            }
        }
        catch {
            $issues.Add("无法解析 Fortified.local.props：$fortifiedPropsPath（$($_.Exception.Message)）")
        }
    }

    if (-not $fortifiedReferencePath) {
        $issues.Add("未找到 Fortified 外部引用。请先运行 tools/sync-libs.ps1，或设置 RIMWORLD_FORTIFIED_DLL / -p:FortifiedReferencePath。")
    }
    else {
        if (-not [System.IO.Path]::IsPathRooted($fortifiedReferencePath)) {
            $fortifiedReferencePath = Join-Path $root $fortifiedReferencePath
        }
        Test-FileAgainstBaseline -Label "Fortified 外部引用" -Path $fortifiedReferencePath `
            -ExpectedFileVersion $fortifiedSpec.fileVersion -ExpectedProductVersion $fortifiedSpec.productVersion `
            -ExpectedSha256 $fortifiedSpec.sha256 -Issues $issues
    }

    if ($issues.Count -gt 0) {
        Stop-WithIssues -Issues $issues -Hint "Libs/ 或 Fortified 外部引用尚未同步到当前基线；请运行 tools/sync-libs.ps1 后再试。"
    }

    Write-Host "依赖基线预检通过：RimWorld $rimworldVersion；Libs 与 Fortified 外部引用均与 tools/rimworld-baseline.json 一致。" -ForegroundColor Green
    return
}

Write-Host "基线校验通过（RimWorld $rimworldVersion），开始同步到 Source/DMSNF/Libs ..." -ForegroundColor Green

foreach ($spec in $gameSpecs) {
    $destinationDir = Split-Path -Parent $spec.destinationPath
    New-Item -ItemType Directory -Force -Path $destinationDir | Out-Null
    Copy-Item -LiteralPath $spec.sourcePath -Destination $spec.destinationPath -Force
    $copiedHash = Get-FileSha256 -Path $spec.destinationPath
    if ($copiedHash -ne $spec.sha256.ToLowerInvariant()) {
        throw "复制后校验失败：$($spec.destinationPath) 的 SHA256 与基线不一致。"
    }
    Write-Host ("  {0,-28} FileVersion={1} ProductVersion={2} sha256={3}..." -f $spec.fileName, $spec.fileVersion, $spec.productVersion, $spec.sha256.Substring(0, 12))
}

$harmonyDestinationDir = Split-Path -Parent $harmonyDestinationPath
New-Item -ItemType Directory -Force -Path $harmonyDestinationDir | Out-Null
Copy-Item -LiteralPath $harmonyDll -Destination $harmonyDestinationPath -Force
$copiedHarmonyHash = Get-FileSha256 -Path $harmonyDestinationPath
if ($copiedHarmonyHash -ne $harmonySpec.sha256.ToLowerInvariant()) {
    throw "复制后校验失败：$harmonyDestinationPath 的 SHA256 与基线不一致。"
}
Write-Host ("  {0,-28} Mod={1} Assembly={2} ProductVersion={3} sha256={4}..." -f "0Harmony.dll", $harmonySpec.modVersion, $harmonySpec.assemblyVersion, $harmonySpec.productVersion, $harmonySpec.sha256.Substring(0, 12))

# Fortified is an external prerequisite, not a vendored library.
$legacyFortifiedDll = Join-Path $libsRoot "Fortified\Fortified.dll"
if (Test-Path -LiteralPath $legacyFortifiedDll) {
    Remove-Item -LiteralPath $legacyFortifiedDll -Force
    Write-Host "已移除旧的 Libs/Fortified/Fortified.dll（Fortified 不再内置）。"
}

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
Write-Host ("  Fortified ProductVersion={0} sha256={1}..." -f $fortifiedSpec.productVersion, $fortifiedSpec.sha256.Substring(0, 12))

Write-Host "已同步到 Source/DMSNF/Libs（该目录下的 DLL 已被 .gitignore 忽略，请勿提交）。"
