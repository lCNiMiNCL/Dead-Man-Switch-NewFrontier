# Verify that building the same source twice produces identical DMSNF.dll.
# Usage:
#   powershell -ExecutionPolicy Bypass -File tools/verify-deterministic.ps1
#   powershell -ExecutionPolicy Bypass -File tools/verify-deterministic.ps1 -Configuration Debug
param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$outA = Join-Path $env:TEMP "dmsnf_det_a"
$outB = Join-Path $env:TEMP "dmsnf_det_b"

Push-Location $root
try {
    try {
        & (Join-Path $PSScriptRoot "sync-libs.ps1") -VerifyOnly
    }
    catch {
        throw "Dependency baseline preflight failed. Run tools/sync-libs.ps1 first. $($_.Exception.Message)"
    }

    Remove-Item -Recurse -Force $outA, $outB -ErrorAction SilentlyContinue
    dotnet build "Source/DMSNF/DMSNF.csproj" --configuration $Configuration -v:minimal -t:Rebuild -p:OutputPath=$outA -p:AppendTargetFrameworkToOutputPath=false
    if ($LASTEXITCODE -ne 0) { throw "first build failed" }
    dotnet build "Source/DMSNF/DMSNF.csproj" --configuration $Configuration -v:minimal -t:Rebuild -p:OutputPath=$outB -p:AppendTargetFrameworkToOutputPath=false
    if ($LASTEXITCODE -ne 0) { throw "second build failed" }

    $hashA = (Get-FileHash "$outA/DMSNF.dll").Hash
    $hashB = (Get-FileHash "$outB/DMSNF.dll").Hash
    if ($hashA -ne $hashB) {
        Write-Host "hashA=$hashA"
        Write-Host "hashB=$hashB"
        throw "Deterministic build check failed: same source produced different DLL bytes"
    }
    Write-Host "Deterministic OK: $hashA"
}
finally {
    Pop-Location
}
