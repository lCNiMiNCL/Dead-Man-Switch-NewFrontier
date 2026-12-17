# Contributing to DMSNF

感谢你愿意为 DMSNF 贡献代码、翻译或文档。请阅读以下协作约定。

## 开发环境

- **RimWorld：** 1.7
- **.NET：** .NET 10（`net10.0`），使用 .NET SDK 10.0.302（由根目录 `global.json` 固定）
- **IDE：** Visual Studio 2022 / Rider / VS Code + C# Dev Kit 均可
- **依赖 DLL：** 编译期参考 DLL 不入库，由 `tools/sync-libs.ps1` 从本机 RimWorld 1.7 与 Harmony 创意工坊模组同步到 `Source/DMSNF/Libs/`；Fortified Features Framework 不内置，构建时从本机已安装的 AOBA.Framework 外部引用

首次拉取后，先运行同步脚本（需要本机已安装 RimWorld 1.7 与 Fortified Features Framework，并订阅 Harmony）：

```powershell
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1
```

脚本会生成以下布局，`DMSNF.csproj` 的引用路径保持不变：

- `Libs/0Harmony/0Harmony.dll`
- `Libs/RimWorld/Assembly-CSharp.dll`
- `Libs/UnityStubs/UnityStubs.dll`
- `Libs/Waylith/Waylith.dll`
- `Libs/Waylith/Waylith.UnityCompat.dll`

`Fortified` 不会出现在 `Libs/` 中。同步脚本只检测本机 AOBA.Framework 并把其 DLL 路径写入被忽略的 `Source/DMSNF/Fortified.local.props`，构建外部引用该 DLL；该 props 文件不得提交。

## 常用命令

```powershell
# 同步编译期参考 DLL（首次拉取、游戏或创意工坊依赖更新后执行）
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1

# 构建 Debug / Release
dotnet build Source/DMSNF/DMSNF.csproj -c Debug
dotnet build Source/DMSNF/DMSNF.csproj -c Release

# 重建并提交 DLL
powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1

# 校验仓库 DLL 与本地构建一致
powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1

# 或者一条龙（构建 → 部署 → 制品一致 → 单测 → 配置校验 → 格式）：
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1

# 本机 testhost 父进程查询权限异常时，本地可使用：
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1 -DisableMSTestParentProcessQuery

# 校验确定性构建
powershell -ExecutionPolicy Bypass -File tools/verify-deterministic.ps1

# 校验 XML / DefOf / 翻译键
python tools/validate_config.py

# 运行纯逻辑单元测试
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj

# 本机 testhost 父进程查询权限异常时的本地绕过方式（CI 不使用）：
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj -p:_MSTestEnableParentProcessQuery=false

# 校验测试项目格式
dotnet format Source/DMSNF.Tests/DMSNF.Tests.csproj --verify-no-changes
```

详细构建说明见 [Source/DMSNF/README_build.md](Source/DMSNF/README_build.md)。

## 代码风格

- 缩进使用 4 空格，不使用 Tab。
- 类型与成员命名使用 PascalCase，局部变量使用 camelCase。
- 公开 API 尽量添加 XML 文档注释或清晰注释。
- 新增翻译键时，必须同时维护 `1.7/Languages/ChineseSimplified/Keyed/` 与 `1.7/Languages/English/Keyed/`。
- 修改 Def/翻译/兼容 Patch 后，提交前运行 `python tools/validate_config.py`。

## Worktree 与分支安全检查

在同一个 worktree 切换分支前，先只读确认仓库身份和当前状态：

```powershell
git worktree list
git rev-parse --show-toplevel
git branch --show-current
git status --short --branch
```

`D:\Steam\steamapps\common\RimWorld\Mods\The-Deadman-s-Switch-New-Frontier` 是指向 `D:\ModDev\NewFrontier-dev` 的 junction，不是独立仓库；worktree 的完整清单和清理规则见 [Repository_Workflow.md](Source/DMSNF/Docs/Repository_Workflow.md)。

## 提交与 PR 流程

- 当前唯一标准集成分支是 `origin/main`。`dev` 不是有效集成分支，不得作为新分支来源或 PR 目标；未来所有 PR 均以 `main` 为目标分支。
- 创建分支前先同步远端基线，并从 `origin/main` 开始：

```powershell
git fetch origin
git switch -c feat/xxx origin/main
```

- 分支命名规范：
  - `feat/xxx`：新功能
  - `fix/xxx`：缺陷修复
  - `docs/xxx`：文档
  - `chore/xxx`：构建、依赖、工具链或仓库维护
- 一个 PR 只做一个主题；不要把功能、依赖更新、文档删除混在同一 PR。
- 已推送、已共享的 PR 分支默认使用 `git merge origin/main` 同步主干；不要对这类分支 rebase 后 force-push。
- 完成改动后至少执行：
  - `dotnet build Source/DMSNF/DMSNF.csproj -c Release`
  - `python tools/validate_config.py`
  - `dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj -c Release`；本机 testhost 父进程权限异常时可附加 `-p:_MSTestEnableParentProcessQuery=false`
  - 若 DLL 需要更新，执行 `tools/rebuild-dll.ps1`、`tools/check-committed-dll.ps1`，再提交新的 `Assemblies/DMSNF.dll`
- 提交信息使用清晰的中文或英文描述，可引用 TODO 编号。
- 如果你以后要恢复 `dev`，必须同时恢复远端分支、设置保护规则、明确合并方向，并先更新本文件与 [Repository_Workflow.md](Source/DMSNF/Docs/Repository_Workflow.md)；在此之前 `dev` 不是有效集成分支。

## 注意事项

- 不要提交 `Assemblies/*.pdb`。
- 不要提交 `Source/DMSNF/Libs/**/*.dll`（已被 `.gitignore` 忽略，且游戏程序集不可再分发）；不要提交 `Source/DMSNF/Fortified.local.props`；`Fortified.dll` 在任何路径都不得进入 Git；不要使用 `git add -f` 绕过。
- 不要提交个人本地脚本（`tools/*.local.ps1` 已被忽略）。
- 不要直接修改 `Assemblies/DMSNF.dll`；应通过源码构建后由脚本生成。
- 不要使用 `git add -A`；只暂存明确审查过的路径。
- DLL 冲突、文档删除冲突、自动合并文件和 worktree 清理规则见 [Repository_Workflow.md](Source/DMSNF/Docs/Repository_Workflow.md)。

发布前请参考 [Source/DMSNF/Docs/RELEASE.md](Source/DMSNF/Docs/RELEASE.md) 的检查清单。
