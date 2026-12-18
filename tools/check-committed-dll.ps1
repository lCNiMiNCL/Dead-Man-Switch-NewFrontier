# Check whether committed Assemblies/DMSNF.dll matches a fresh Release build.
# Usage:
#   powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1
#   powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1 -Configuration Debug
param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $env:TEMP "dmsnf_check"
$committedDll = Join-Path $root "Assemblies/DMSNF.dll"

Push-Location $root
try {
    try {
        & (Join-Path $PSScriptRoot "sync-libs.ps1") -VerifyOnly
    }
    catch {
        throw "Dependency baseline preflight failed. Run tools/sync-libs.ps1 first. $($_.Exception.Message)"
    }

    Remove-Item -Recurse -Force $out -ErrorAction SilentlyContinue
    dotnet build "Source/DMSNF/DMSNF.csproj" --configuration $Configuration -v:minimal -p:OutputPath=$out -p:AppendTargetFrameworkToOutputPath=false
    if ($LASTEXITCODE -ne 0) { throw "build failed" }

    $committedHash = (Get-FileHash $committedDll).Hash
    $builtHash = (Get-FileHash "$out/DMSNF.dll").Hash
    if ($committedHash -ne $builtHash) {
        Write-Host "Committed DLL differs from $Configuration build."
        Write-Host "committed=$committedHash"
        Write-Host "built    =$builtHash"
        exit 1
    }
    Write-Host "Committed DLL matches $Configuration build: $committedHash"
}
finally {
    Pop-Location
}
