# 在本机打出发布包（镜像 .github/workflows/release.yml 的 Stage mod files / archive 步骤）。
# 用于未注册自托管 runner 时的手动发布，见 Source/DMSNF/Docs/RELEASE.md。
# 用法（仓库根目录）：
#   powershell -ExecutionPolicy Bypass -File tools/package-release.ps1 -Tag v0.4.0
#   powershell -ExecutionPolicy Bypass -File tools/package-release.ps1 -Tag v0.4.0 -OutputPath "$env:TEMP\DMSNF-v0.4.0.zip"
param(
    [Parameter(Mandatory = $true)][string]$Tag,
    [string]$OutputPath
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutputPath) { $OutputPath = Join-Path $env:TEMP "DMSNF-$Tag.zip" }

$items = @(
    "About",
    "1.7",
    "Assemblies",
    "Textures",
    "LoadFolders.xml",
    "Retrofit_Compatibility_Whitelist.txt",
    "README.md",
    "LICENSE"
)

Push-Location $root
$stage = Join-Path $env:TEMP ("dmsnf_package_" + [guid]::NewGuid().ToString("N"))
try {
    New-Item -ItemType Directory -Force -Path $stage | Out-Null
    foreach ($item in $items) {
        if (-not (Test-Path -LiteralPath $item)) { throw "缺少打包项：$item" }
        Copy-Item -LiteralPath $item -Destination $stage -Recurse
    }

    # 与 CI 一致：不打包 PDB、Libs 参考 DLL 与 Fortified.dll；Assemblies/DMSNF.dll 是唯一允许的 DLL。
    Get-ChildItem -LiteralPath $stage -Recurse -File -Filter "*.pdb" | Remove-Item -Force
    $forbidden = @(Get-ChildItem -LiteralPath $stage -Recurse -File | Where-Object {
        $rel = $_.FullName.Substring($stage.Length + 1)
        $_.Name -eq "Fortified.dll" -or
        $_.Extension -eq ".pdb" -or
        ($_.Extension -eq ".dll" -and $rel -ne (Join-Path "Assemblies" "DMSNF.dll")) -or
        $_.FullName -match '[\\/]Libs[\\/]'
    })
    if ($forbidden.Count -gt 0) {
        $forbidden | ForEach-Object { Write-Host "forbidden: $($_.FullName)" }
        throw "发布包含有禁止文件（Fortified.dll / 参考 DLL / PDB / Libs）"
    }
    if (-not (Test-Path -LiteralPath (Join-Path $stage "Assemblies\DMSNF.dll"))) {
        throw "发布包缺少 Assemblies/DMSNF.dll"
    }

    $outDir = Split-Path -Parent $OutputPath
    if ($outDir -and -not (Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Force -Path $outDir | Out-Null }
    if (Test-Path -LiteralPath $OutputPath) { Remove-Item -LiteralPath $OutputPath -Force }
    Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $OutputPath -CompressionLevel Optimal
    if (-not (Test-Path -LiteralPath $OutputPath)) { throw "压缩失败：$OutputPath" }

    $hash = (Get-FileHash -LiteralPath $OutputPath -Algorithm SHA256).Hash
    Write-Host "Release package: $OutputPath"
    Write-Host "SHA256: $hash"
    Write-Host "Package checks passed: Assemblies/DMSNF.dll present; no Fortified.dll / Libs DLL / PDB included."
}
finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
    Pop-Location
}
