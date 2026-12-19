# Contributing to DMSNF

感谢你愿意为 DMSNF 贡献代码、翻译或文档。本文档是唯一的协作入口：开发环境、常用命令、分支与 PR、合并冲突和未跟踪文件处理规则都在这里；发布前检查见 [Source/DMSNF/Docs/RELEASE.md](Source/DMSNF/Docs/RELEASE.md)。

## 开发环境

- **RimWorld：** 1.7
- **.NET：** .NET 10（`net10.0`），使用 .NET SDK 10.0.302（由根目录 `global.json` 固定）
- **IDE：** Visual Studio 2022 / Rider / VS Code + C# Dev Kit 均可
- **依赖 DLL：** 编译期参考 DLL 不入库，由 `tools/sync-libs.ps1` 从本机 RimWorld 1.7 与 Harmony 创意工坊模组同步到 `Source/DMSNF/Libs/`；Fortified Features Framework 不内置，构建时从本机已安装的 AOBA.Framework 外部引用。来源与许可证说明见 [Libs/README.md](Source/DMSNF/Libs/README.md)。
- **依赖基线：** `tools/rimworld-baseline.json` 记录 `Version.txt`、4 个游戏程序集、Harmony 与 Fortified 的期望版本/SHA256，是依赖版本的唯一事实来源；同步脚本只有在全部匹配基线时才复制文件，不匹配会立即失败并指出具体依赖项。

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

只做只读预检可运行 `tools/sync-libs.ps1 -VerifyOnly`；`verify-all.ps1`、`rebuild-dll.ps1`、`check-committed-dll.ps1`、`verify-deterministic.ps1` 在构建前会自动调用它。指向 Fortified 的优先级为 `-p:FortifiedReferencePath=...` > `RIMWORLD_FORTIFIED_DLL` > `Fortified.local.props`。

**没有游戏安装的机器**可以运行静态检查与纯逻辑单测（`DMSNF.Tests` 只链接纯逻辑源码，不引用游戏 DLL），但不能构建主程序集 `DMSNF.csproj`；提交的 `Assemblies/DMSNF.dll` 必须能由同一基线通过 `tools/rebuild-dll.ps1` 重建，并由自托管 CI/校验脚本比对 hash。

## 常用命令

```powershell
# 同步编译期参考 DLL（首次拉取、游戏或创意工坊依赖更新后执行）
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1

# 只读预检依赖基线（不写任何文件）
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1 -VerifyOnly

# 构建 Debug / Release
dotnet build Source/DMSNF/DMSNF.csproj -c Debug
dotnet build Source/DMSNF/DMSNF.csproj -c Release

# 重建并提交 DLL
powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1

# 校验仓库 DLL 与本地构建一致
powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1

# 或者一条龙（依赖预检 → 构建 → 部署 → 制品一致 → 单测 → 配置校验 → 格式提示 → 确定性构建）：
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1

# 本机 testhost 父进程查询权限异常时，本地可使用：
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1 -DisableMSTestParentProcessQuery

# 校验确定性构建
powershell -ExecutionPolicy Bypass -File tools/verify-deterministic.ps1

# 本机打出发布包（未注册自托管 runner 时手动发布；先完成本地验证）
powershell -ExecutionPolicy Bypass -File tools/package-release.ps1 -Tag vX.Y.Z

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

## 版本与格式耦合

- `About/About.xml` 的 `modVersion`、`Source/DMSNF/Properties/AssemblyInfo.cs` 的 `AssemblyVersion`（格式 `x.y.z.0`，`AssemblyFileVersion` 同步保持一致）、`README.md` 的 `Mod 版本：` 行与 `CHANGELOG.md` 的 `## [x.y.z]` 标题必须保持一致，由 `python tools/validate_config.py` 强制校验。
- 不要改动这四处既有格式（例如 README 的 `**Mod 版本：**` 写法、CHANGELOG 的 `## [x.y.z]` 标题）；发版时只更新版本号并补 CHANGELOG 小节。

## 代码风格

- 缩进使用 4 空格，不使用 Tab。
- 类型与成员命名使用 PascalCase，局部变量使用 camelCase。
- 公开 API 尽量添加 XML 文档注释或清晰注释。
- 新增翻译键时，必须同时维护 `1.7/Languages/ChineseSimplified/Keyed/` 与 `1.7/Languages/English/Keyed/`。
- 修改 Def/翻译/兼容 Patch 后，提交前运行 `python tools/validate_config.py`。
- 修改 Fortified 相关直接引用/反射目标后，同步更新 `Source/DMSNF/Docs/Fortified_Interop_Inventory.md` 与运行时自检；升级 Fortified 时按该清单回归。

## 分支、PR 与合并同步

### 基线与分支

- 唯一标准集成分支与 PR 默认目标分支是 `main`。新工作从最新 `origin/main` 创建，不直接在 `main` 上开发或推送。

```powershell
git fetch origin
git switch -c feat/xxx origin/main
```

- 如果 `git fetch origin` 因本机凭据或网络失败，先解决访问问题，不要在未确认远端基线的情况下开始开发。
- 分支命名：`feat/xxx` 新功能、`fix/xxx` 缺陷修复、`docs/xxx` 文档、`chore/xxx` 构建/依赖/工具链/仓库维护；名称简短、小写英文与连字符。
- 一个 PR 只做一个主题；功能、依赖更新、文档删除、构建产物更新与无关格式化不要混在同一 PR。审查者应能只读标题、描述和文件列表判断该 PR 的单一目的。
- 提交信息使用清晰的中文或英文描述，可引用 TODO 编号。
- `dev` 已废弃，统一使用 `main`。
- PR 描述按 [.github/PULL_REQUEST_TEMPLATE.md](.github/PULL_REQUEST_TEMPLATE.md) 完整填写。
- 本仓库公开前做过干净历史重建：旧 PR 号、旧分支与旧提交哈希均已不可用，请勿在 Issue、PR 或文档中引用。旧历史保留在旧归档库；仓库文档中不要写本机路径或内部协作痕迹。
- PR 至少需通过托管 runner 上的 `checks`（单测 / `validate_config.py` / `dotnet format` / 参考 DLL 与 Fortified 不入库守卫），它是 `main` 分支保护要求的必需检查；`checks` 不编译模组源码，涉及 C#/XML/Def 的改动请先在本机跑 `tools/verify-all.ps1`（含 Release 构建与确定性构建）。`.github/workflows/ci.yml` 另含受信任的 `build` job（自托管 `self-hosted, windows, rimworld` runner，仅同仓库分支的 push/PR），负责同步并校验依赖基线、编译、单测与 DLL 一致性；runner 尚未注册或尚未设为必需检查时，以本机 `verify-all.ps1` 结果为准。

### 同步与合并

- 已推送、已进入审查的 PR 分支需要同步主干时，使用 `git merge origin/main`，不要 rebase 后 force-push。
- 不对任何分支 force-push。PR 合并后 GitHub 会自动删除该 PR 的 head 分支（`delete_branch_on_merge=true`）；未合并分支、本地分支与 worktree 的删除仍需先确认：用 `git branch -vv`、`git log --oneline origin/main..<branch>`、`git worktree list` 确认无独有提交并获得维护者明确同意，优先 `git branch -d`，不要自动执行 `git remote prune` / `git worktree prune`。
- 合并同步提交后至少执行：Release 构建、`python tools/validate_config.py`、`dotnet test`；涉及 DLL 时按 [DLL 二进制冲突](#dll-二进制冲突)的步骤重建并校验。

### Worktree 安全提醒

- 多个 worktree 共享分支与 Git 元数据。切换、合并、暂存或清理前先用只读命令确认仓库身份和状态：

```powershell
git worktree list
git rev-parse --show-toplevel
git branch --show-current
git status --short --branch
```

- 不要依赖当前目录名或固定路径判断仓库身份；确认根目录与预期 worktree 一致后再操作。同一 worktree 切换分支时未跟踪文件通常会被保留，注意不要把调试资料带入其他 PR。

## 合并冲突处理

冲突解决不能只看文件最终存在，必须按主题确认保留哪一侧的内容，并在 PR 描述中记录非显而易见的决定。

### DLL 二进制冲突

`Assemblies/DMSNF.dll` 是源码构建产物，不能按文本挑选一侧。发生冲突时：

1. **禁止**使用 `git checkout --ours`、`git checkout --theirs` 或等价的 `git restore --ours/--theirs` 解决 DLL。
2. 先解决全部 C# 源码、XML、csproj 和文档冲突，确认工作树中没有冲突标记，并暂存源码/XML 的解决结果。
3. 执行 Release 构建：`dotnet build Source/DMSNF/DMSNF.csproj -c Release`。
4. 用 `powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1` 重新生成制品。
5. 运行 `powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1`，只有通过后才允许 `git add Assemblies/DMSNF.dll`；`Assemblies/*.pdb` 不提交。

构建或校验不通过时保持 DLL 冲突未解决，继续修复源码或构建环境，不要提交“看起来合并成功”的二选一 DLL。

### 文档删除

- 当前分支删除文档而 `main` 更新了同一文档时，先用 `git show origin/main:<path>` 查看 `main` 最新版本，判断保留、归档还是合并后再删。
- 删除决定写进 PR 描述：删除原因、是否已归档（优先仓库内 `Source/DMSNF/Docs/archive/`）、关键内容迁移到了哪里。
- 删除后更新全部引用，确认没有指向已删除文件或旧路径的链接。

### 自动合并文件人工复核

Git 自动合并成功不等于语义正确。以下文件发生自动合并时必须人工检查：

- `CHANGELOG.md`：无重复条目、丢失段落，版本号与顺序正确。
- `Source/DMSNF.Tests/DMSNF.Tests.csproj`：同时保留 `main` 和当前分支需要的 `PackageReference`、`Compile Include` 及链接路径。
- 其他 csproj、XML、`.gitignore`、`.gitattributes` 与 CI 配置：确认合并结果仍满足双方意图。

可用 `git diff --check`、`git diff --cached -- CHANGELOG.md Source/DMSNF.Tests/DMSNF.Tests.csproj`，必要时用 `git show origin/main:<path>` 对比两侧版本。

## 未跟踪文件与暂存

- 不使用 `git add -A`、`git add .` 等宽范围暂存命令，只暂存明确审查过的路径；暂存前后检查 `git status --short` 与 `git diff --cached --name-only`。
- 未跟踪文件按三类处理：
  1. **正式设计文档**：移动到 `Source/DMSNF/Docs/` 等明确文档目录，更新引用，在独立 `docs/*` PR 中提交。
  2. **明确生成物**：使用精确路径或最小目录规则加入 `.gitignore`，并注明来源；不用过宽的 `*.html`、`*.svg`、`*.md` 规则。
  3. **归属不明**：停止处理并询问维护者，不删除、移动、忽略或暂存。
- 不要为了“让 `git status` 变干净”而删除或忽略未知未跟踪文件；一次性资料与草稿放在仓库外个人目录。

## 注意事项

- 不要提交 `Assemblies/*.pdb`。
- 不要提交 `Source/DMSNF/Libs/**/*.dll`（游戏程序集不可再分发）；不要提交 `Source/DMSNF/Fortified.local.props`；`Fortified.dll` 在任何路径都不得进入 Git；不要使用 `git add -f` 绕过。
- 不要提交个人本地脚本（`tools/*.local.ps1` 已被忽略）。
- 不要直接修改 `Assemblies/DMSNF.dll`；应通过源码构建后由脚本生成。
- 不 force-push；不手动删除未确认的分支或 worktree（PR 合并后由 GitHub 自动删除 head 分支）。
- DLL 冲突、文档删除、自动合并文件复核与未跟踪文件处理见本文档[合并冲突处理](#合并冲突处理)与[未跟踪文件与暂存](#未跟踪文件与暂存)。

发布前请参考 [Source/DMSNF/Docs/RELEASE.md](Source/DMSNF/Docs/RELEASE.md) 的检查清单。
