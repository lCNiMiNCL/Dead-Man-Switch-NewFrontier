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
