# DMSNF 发布检查清单

发布前按顺序执行以下检查。任何一步失败都不要发布。

## 1. 版本号一致性

以下四处版本必须一致，由 `python tools/validate_config.py` 强制校验；只更新版本号，不要改动既有格式：

- [ ] `About/About.xml` 的 `modVersion` 已更新（如 `0.4.0`）
- [ ] `Source/DMSNF/Properties/AssemblyInfo.cs` 的 `AssemblyVersion` 与之一致（`AssemblyFileVersion` 同步保持，格式 `x.y.z.0`）
- [ ] `README.md` 中的 `**Mod 版本：**` 行已同步（保持该写法）
- [ ] `CHANGELOG.md` 已包含 `## [x.y.z]` 标题（保持该标题格式）

## 2. 本地构建与校验

```powershell
# 只读预检依赖基线（verify-all / rebuild-dll 也会自动调用）
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1 -VerifyOnly

# 完整本地验证：Release 构建、DLL 一致性、单测、配置校验、确定性构建（格式检查失败仅提示）
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1
```

需要时单条执行 `tools/rebuild-dll.ps1`、`tools/check-committed-dll.ps1`、`python tools/validate_config.py`、`dotnet test`、`dotnet format`，用法见 [CONTRIBUTING.md](../../../CONTRIBUTING.md#常用命令)。`verify-all.ps1` 会覆盖 `Assemblies/DMSNF.dll`，运行前请关闭游戏。

## 3. 格式化门禁

```powershell
dotnet format Source/DMSNF.Tests/DMSNF.Tests.csproj --verify-no-changes
```

本地 `verify-all.ps1` 的格式检查仅提示；PR 的托管 `checks` 会把这条作为必须通过的检查，提交前可单独确认。

## 4. CI

- 推送与 PR 自动只运行 GitHub 托管 runner 上的 `checks` job：单测、配置校验、格式检查，以及“`Libs` 下 DLL、任意位置的 `Fortified.dll` 与 `Fortified.local.props` 不被 Git 跟踪”的守卫。它是 `main` 分支保护要求的必需检查。
- 托管 runner 无法获得游戏参考 DLL，不做完整构建。完整构建在本机用 `tools/verify-all.ps1`（含确定性构建）执行；或注册带 `self-hosted, windows, rimworld` 标签的 runner 后，手动触发 `.github/workflows/build.yml`（该机器需安装 RimWorld 1.7、订阅 Harmony 并安装外部 Fortified Features Framework）。
- tag `vX.Y.Z` 会触发 `.github/workflows/release.yml`，但只有自托管 runner 存在时才真正构建并上传发布包。当前**未注册自托管 runner**，因此发布前需按 §2 在本机完成验证并手动发布。

## 5. 发布

- [ ] 合并到 `main`，确认托管 `checks` 通过
- [ ] 本机完成 §2 的 `verify-all.ps1`（含确定性构建），Release 构建无警告
- [ ] 依赖基线校验通过，且已提交 DLL 来自同一份 `tools/rimworld-baseline.json`
- [ ] 确认 `About/About.xml` 的 `modVersion` 与计划创建的 tag 一致（如 `v0.4.0`）
- [ ] 发布包不含 `Fortified.dll`、`Libs` 下的 DLL、`.pdb` 或 `Assemblies/DMSNF.dll` 以外的 DLL
- [ ] 当前未注册自托管 runner：按以下步骤手动发布
  1. 在已通过验证的工作树执行 `powershell -ExecutionPolicy Bypass -File tools/package-release.ps1 -Tag vX.Y.Z`：按 `release.yml` 的清单打包（`About`、`1.7`、`Assemblies`、`Textures`、`LoadFolders.xml`、`Retrofit_Compatibility_Whitelist.txt`、`README.md`、`LICENSE`），自动校验不含 `Fortified.dll`、`Libs` 参考 DLL 与 `*.pdb`，输出 zip 路径与 SHA256。
  2. 在 GitHub Releases 以对应 tag 创建 Release，上传该 zip（`release.yml` 正常触发时会自动生成发布说明，可沿用或手写）。
- [ ] （可选，注册 runner 后）创建 tag `vX.Y.Z` 会触发 `release.yml` 自动完成构建、打包与上传；否则不要依赖 tag 触发产出发布包。
