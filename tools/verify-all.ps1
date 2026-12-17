# 本地一条龙门禁：构建、DLL 一致性、单测、配置校验、格式提示、确定性构建。
# 与 .github/workflows/ci.yml 的 checks 互补（托管 checks 不编译模组源码）。
# 用法（仓库根目录）：
#   powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1
#   powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1 -DisableMSTestParentProcessQuery
# 注意：第 2 步会覆盖 Assemblies/DMSNF.dll，**游戏必须关掉**（否则文件被占用）。
# -DisableMSTestParentProcessQuery 仅用于本机 testhost 父进程权限异常；CI 继续使用普通命令。
param(
    [switch]$DisableMSTestParentProcessQuery
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    Write-Host "[1/7] 构建 Release ..." -ForegroundColor Cyan
    dotnet build "Source/DMSNF/DMSNF.csproj" --configuration Release -v:minimal -p:NuGetAudit=false
    if ($LASTEXITCODE -ne 0) { throw "构建失败" }

    Write-Host "[2/7] 重新部署 Assemblies/DMSNF.dll ..." -ForegroundColor Cyan
    & (Join-Path $PSScriptRoot "rebuild-dll.ps1")

    Write-Host "[3/7] 校验制品与源码一致 ..." -ForegroundColor Cyan
    & (Join-Path $PSScriptRoot "check-committed-dll.ps1")

    Write-Host "[4/7] 单元测试 ..." -ForegroundColor Cyan
    $testArgs = @(
        "test",
        "Source/DMSNF.Tests/DMSNF.Tests.csproj",
        "--configuration", "Release",
        "-v:minimal",
        "-p:NuGetAudit=false"
    )
    if ($DisableMSTestParentProcessQuery) {
        $testArgs += "-p:_MSTestEnableParentProcessQuery=false"
    }
    dotnet @testArgs
    if ($LASTEXITCODE -ne 0) { throw "单元测试失败" }

    Write-Host "[5/7] XML / DefOf / 本地化校验 ..." -ForegroundColor Cyan
    python tools/validate_config.py
    if ($LASTEXITCODE -ne 0) { throw "配置校验失败" }

    Write-Host "[6/7] 代码格式（测试工程，仅提示）..." -ForegroundColor Cyan
    dotnet format "Source/DMSNF.Tests/DMSNF.Tests.csproj" --verify-no-changes --no-restore
    if ($LASTEXITCODE -ne 0) { Write-Host "  （格式检查未通过，仅提示；CI 会拦）" -ForegroundColor Yellow }

    Write-Host "[7/7] 确定性构建 ..." -ForegroundColor Cyan
    & (Join-Path $PSScriptRoot "verify-deterministic.ps1")
    if ($LASTEXITCODE -ne 0) { throw "确定性构建校验失败" }

    Write-Host "全部通过。" -ForegroundColor Green
}
finally {
    Pop-Location
}
