# DMSNF 构建说明（协作版）

## 1) 依赖 DLL 放置规则

将编译所需依赖统一放在项目内，避免每个人本地路径不同导致无法编译：

- `Source/DMSNF/Libs/0Harmony/0Harmony.dll` — 来自 Harmony 1.7（brrainz.harmony 创意工坊 `1.7/Assemblies/`），模组版本 3.0.1.0 / 程序集版本 3.0.0.0-rc.3
- `Source/DMSNF/Libs/Fortified/Fortified.dll` — 来自 Fortified Feature Framework 1.7（AOBA.Framework 创意工坊 `1.7/Assemblies/`），当前构建版本 1.0.0+b81b26e
- `Source/DMSNF/Libs/RimWorld/Assembly-CSharp.dll` — 来自 RimWorld 1.7 游戏根目录，当前为 1.7.9810.32479
- `Source/DMSNF/Libs/UnityStubs/UnityStubs.dll` — 1.7 的 Unity 兼容层（游戏根目录），当前为 1.0.0+a3b7c119
- `Source/DMSNF/Libs/Waylith/Waylith.dll` — 1.7 自研引擎程序集（游戏根目录），当前为 1.0.0+628d8b79
- `Source/DMSNF/Libs/Waylith/Waylith.UnityCompat.dll` — 1.7 引擎兼容层（游戏根目录），当前为 1.0.0+628d8b79

> 1.7 起不再使用 Unity 的拆分模块（`UnityEngine.*.dll`）；这些文件在 RimWorld 1.7 目录中已不存在。
> 若后续新增依赖，也统一放在 `Source/DMSNF/Libs/<PackageName>/` 下，并在对应目录放 `.gitkeep` 占位。
> 移除依赖时，同步删除 csproj 中的 `<Reference>` 节点与 `Libs/` 下对应目录。

## 1.5) 版本要求

- **RimWorld**：1.7（`Assembly-CSharp` 1.7.9810.32479）
- **.NET**：10（csproj 中 `<TargetFramework>net10.0</TargetFramework>`）
- **.NET SDK**：10.0.302（由根目录 `global.json` 固定，`rollForward` 为 `latestPatch`）
- **Harmony**：3.0.1.0（程序集版本 3.0.0.0-rc.3，与 RimWorld 1.7 的 brrainz.harmony 一致）
- **Fortified Feature Framework**：1.7 版（AOBA.Framework，`1.0.0+b81b26e`）
- **UnityStubs / Waylith**：随当前游戏版本同步更新（`UnityStubs 1.0.0+a3b7c119`，`Waylith 1.0.0+628d8b79`）
- **IDE 建议**：Visual Studio 2022 / Rider 2023.3+ / VS Code + C# Dev Kit

## 2) 本地环境要求

项目不再依赖 `RIMWORLD_MANAGED_DIR` 或 `Directory.Build.props`。
拉取仓库后，只要 `Libs` 目录中的 DLL 完整即可直接编译。

> 首次拉取后需检查 `Libs/` 下各 DLL 是否存在；当前 0Harmony、Fortified、Assembly-CSharp、UnityStubs 与 Waylith 系列 DLL 已随仓库提交。
> 若缺失，按 `1)` 的说明从 RimWorld 1.7 游戏根目录或对应创意工坊 `1.7/Assemblies/` 复制。

IDE 配置建议：
- VS：「工具 → 选项 → 文本编辑器 → C# → 制表符」建议设为「插入空格」，大小 4（项目主流风格）
- Rider：「Settings → Editor → Code Style → C# → Tabs and Indents」同上

## 2.5) 常见构建问题排查

- **错误：找不到 `Assembly-CSharp.dll`**
  - 检查 `Libs/RimWorld/Assembly-CSharp.dll` 是否存在；若缺失，从 RimWorld 1.7 游戏根目录复制
- **错误：找不到 `UnityStubs` / `Waylith`**
  - 1.7 的 Unity 类型在 `UnityStubs.dll`，引擎类型在 `Waylith.dll`；两者都从游戏根目录复制
- **错误：找不到类型或命名空间 `DMSNF.ColonialOffice`**
  - SDK 风格项目默认包含 `Source/DMSNF/` 下所有 `.cs`；确认文件确实位于该目录内，且文件名/命名空间正确
- **编译成功但游戏内报错**
  - 默认构建输出到 `bin/<Configuration>/`；需要更新提交版 DLL 时执行 `tools/rebuild-dll.ps1`
  - 确认 RimWorld 启动时加载了本模组的 `Assemblies/DMSNF.dll`
- **单元测试提示 testhost 无法查询父进程或父进程权限异常**
  - 仅在本机环境执行 `dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj -p:_MSTestEnableParentProcessQuery=false`，或使用 `tools/verify-all.ps1 -DisableMSTestParentProcessQuery`
  - CI 继续使用不带该参数的普通 `dotnet test` 命令

## 3) 编译输出

Debug/Release 默认输出到：

- `bin/Debug/`
- `bin/Release/`

发布/提交时执行 `tools/rebuild-dll.ps1`，它会将 Release DLL 复制到 RimWorld Mod 标准目录：

- `Assemblies/DMSNF.dll`

> 开发期使用 Debug 配置（含可移植调试符号）；发布前切换为 Release 配置（优化 + 不带 PDB）。
> 切换配置在 IDE 的生成配置下拉框（VS：工具栏；Rider：右上角）。

工程化辅助脚本（位于仓库根目录 `tools/`）：

```powershell
# 重建并提交 DLL
powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1

# 校验仓库 DLL 与本地 Release 构建一致
powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1

# 校验确定性构建
powershell -ExecutionPolicy Bypass -File tools/verify-deterministic.ps1

# 校验 XML / DefOf / 翻译键 / LoadFolders
python tools/validate_config.py

# 运行完整本地验证（构建、DLL 一致性、单测、配置校验、格式）
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1

# 本机 testhost 父进程查询权限异常时：
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1 -DisableMSTestParentProcessQuery

# 运行纯逻辑单元测试
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj

# 本机 testhost 父进程查询权限异常时的本地绕过方式（CI 不使用）：
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj -p:_MSTestEnableParentProcessQuery=false

# 校验测试项目格式
dotnet format Source/DMSNF.Tests/DMSNF.Tests.csproj --verify-no-changes

```

## 4) 调试符号文件（PDB）

Debug 构建会生成：

- `bin/Debug/DMSNF.pdb`

执行 `tools/rebuild-dll.ps1 -Configuration Debug` 时会同步复制到：

- `Assemblies/DMSNF.pdb`

这是调试符号文件，用于异常堆栈定位；开发期可保留在本地，但默认不提交到仓库；仓库通过 `.gitignore` 中的 `Assemblies/*.pdb` 规则忽略该文件。

> 若需在玩家环境排查问题，可临时携带 PDB，但勿提交到仓库。
> 提交前确认 `.gitignore` 中 `Assemblies/*.pdb` 规则生效（`git status` 不应出现 pdb 文件）。