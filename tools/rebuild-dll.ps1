# Rebuild DMSNF.dll for release/commit.
# Usage:
#   powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1
#   powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1 -Configuration Debug
param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    Write-Host "[1/2] 依赖基线预检（只读）..." -ForegroundColor Cyan
    try {
        & (Join-Path $PSScriptRoot "sync-libs.ps1") -VerifyOnly
    }
    catch {
        throw "依赖基线预检失败，已停止。请先阅读上面的不匹配项；若只是尚未同步，请运行 tools/sync-libs.ps1。原始错误：$($_.Exception.Message)"
    }

    Write-Host "[2/2] 构建并更新 Assemblies/DMSNF.dll ..." -ForegroundColor Cyan
    $out = Join-Path $env:TEMP "dmsnf_rebuild"
    $dllOut = Join-Path $root "Assemblies/DMSNF.dll"
    Remove-Item -Recurse -Force $out -ErrorAction SilentlyContinue
    dotnet build "Source/DMSNF/DMSNF.csproj" --configuration $Configuration -v:minimal -p:OutputPath=$out -p:AppendTargetFrameworkToOutputPath=false
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed with exit code $LASTEXITCODE"
    }

    Copy-Item (Join-Path $out "DMSNF.dll") $dllOut -Force
    $pdb = Join-Path $out "DMSNF.pdb"
    if (Test-Path $pdb) {
        Copy-Item $pdb (Join-Path $root "Assemblies/DMSNF.pdb") -Force
    }

    Write-Host "DMSNF.dll rebuilt ($Configuration) -> Assemblies/DMSNF.dll"
}
finally {
    Pop-Location
}
