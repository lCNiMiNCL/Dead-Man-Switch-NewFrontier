# DMSNF 仓库分支与工作流手册

本文档描述 DMSNF 仓库的分支策略、worktree 使用方式、合并冲突处理和二进制文件管理规则。业务开发流程仍以仓库根目录的 [CONTRIBUTING.md](../../../CONTRIBUTING.md) 为入口；发生冲突或准备合并 PR 时，请先阅读本文档相关章节。

## 1. 集成分支与分支策略

### 1.1 唯一标准集成分支

- `origin/main` 是当前唯一标准集成分支和 PR 默认目标分支。
- 新工作必须从最新的 `origin/main` 创建，不直接从本地 `main`、历史 `dev` 或其他旧分支开始。
- 本地 `main` 只是 `origin/main` 的本地镜像；如存在差异，以 `origin/main` 为准。
- 不在 `main` 上直接开发或直接推送提交。仓库管理员执行受控发布操作时也应遵循可审计流程。

创建新分支：

```powershell
git fetch origin
git switch -c feat/xxx origin/main
```

如果 `git fetch origin` 因本机凭据或网络失败，先解决访问问题；不要在未确认远端基线的情况下开始开发。

### 1.2 分支命名

| 前缀 | 用途 |
| --- | --- |
| `feat/xxx` | 新功能或用户可见能力 |
| `fix/xxx` | 缺陷修复 |
| `docs/xxx` | 文档、手册、模板 |
| `chore/xxx` | 构建、依赖、工具链、仓库维护 |

名称应简短、可读，并使用小写英文和连字符；不要在一个分支名中混入多个无关主题。

### 1.3 一个 PR 只做一个主题

- 一个 PR 只处理一个主题。功能新增、依赖库更新、文档删除、构建产物更新和无关格式化不应混在同一 PR。
- 需要同时推进多个主题时，从 `origin/main` 分别创建分支和 PR。
- 审查者应能只读 PR 标题、描述和文件列表就判断该 PR 的单一目的。
- 发布前的依赖更新、构建产物和文档清理应拆分为可单独回滚的 PR。

### 1.4 关于 `dev` 分支

`dev` 当前不是标准集成分支，也不应作为新 PR 的来源或目标。历史上存在的本地 `dev` 分支不得被当作“隐式主干”。

如果以后要恢复 `dev`，必须先同时完成以下事项并更新本文档与 CONTRIBUTING：

1. 恢复远端 `dev` 分支。
2. 为 `dev` 和 `main` 设置明确的保护规则与必需检查。
3. 明确合并方向，例如 `feature/* -> dev`，并仅允许在受控发布流程中执行 `dev -> main`。
4. 通知并确认所有协作者切换到新流程。

在上述条件全部满足前，所有新 PR 仍以 `main` 为目标分支。

## 2. 当前 worktree 拓扑与安全检查

### 2.1 已知 worktree

以下为本次治理审计时的仓库 worktree 快照。分支可能随工作进展变化，操作时始终以实时命令输出为准：

| 路径 | 审计时检出的分支 | 说明 |
| --- | --- | --- |
| `D:/ModDev/NewFrontier-main` | `main` | `main` 的独立 worktree |
| `D:/ModDev/NewFrontier-dev` | 当前开发 worktree（审计时曾检出 `chore/update-libs-1.7.9810`） | 日常开发和本次仓库治理使用 |
| `D:/ModDev/NewFrontier-rel` | `xyzf2023` | 独立发布/工作分支 worktree |

本仓库的 Git 公共元数据位于 `D:/ModDev/NewFrontier-rel/.git`。不要把这些路径当作互不相关的三个仓库；它们共享分支、引用和部分 Git 元数据。

### 2.2 Steam Mods 路径是 junction

`D:\Steam\steamapps\common\RimWorld\Mods\The-Deadman-s-Switch-New-Frontier` 是指向 `D:\ModDev\NewFrontier-dev` 的 junction，不是独立仓库。通过该路径执行的 Git 命令实际作用于同一个 worktree。

在同一 worktree 中切换分支时，未跟踪文件通常会被保留，因此更要在操作前检查分支和文件状态，避免把调试资料误带入其他 PR。

### 2.3 每次操作前的只读检查

```powershell
git worktree list
git rev-parse --show-toplevel
git branch --show-current
git status --short --branch
```

确认命令输出的根目录与预期 worktree 一致后再执行切换、合并、暂存或清理操作。不要依赖当前目录名称判断仓库身份。

### 2.4 分支与 worktree 清理建议

以下仅为清理建议。本次治理不删除任何本地分支、远端分支或 worktree；任何删除都必须先获得用户明确确认。

- `dev`：本次审计时相对 `origin/main` 没有独有提交，且其远端跟踪分支已不存在。满足“已确认无独有提交 + 用户确认”后，可作为旧分支候选清理。
- `feat/space-research-tab`：PR #23 已在本次治理期间合并到 `origin/main`。交付时相对 `origin/main` 无独有提交；在用户明确确认后才可删除本地分支。
- `chore/update-libs-1.7.9810`：PR #23 已合并，交付时相对 `origin/main` 无独有提交，但其远端跟踪分支仍在；在用户明确确认后才可删除本地及远端分支。
- `D:/ModDev/NewFrontier-rel`：当前承载 `xyzf2023`，且是共享 Git 元数据所在 worktree；不要为了清理而直接删除或移动。
- 本地 `main`：交付审计时与 `origin/main` 无独有提交，但落后 8 个提交；它不是删除候选，应在对应 worktree 空闲时用只快进方式更新（例如 `git pull --ff-only`）。
- 删除前先用 `git branch -vv`、`git log --oneline origin/main..<branch>` 和 `git worktree list` 复核。优先使用 `git branch -d`，不要用 `-D` 绕过安全检查；不要自动执行 `git remote prune`、`git worktree prune` 或删除远端引用。

## 3. PR 与合并同步

### 3.1 PR 基线

- 所有 PR 默认从 `origin/main` 拉出，并以 `main` 为目标分支。
- PR 模板中的 From branch、Target branch、同步状态和验证项必须完整填写。
- 已推送的 PR 分支如需同步主干，优先在 PR 分支执行：

```powershell
git fetch origin
git merge origin/main
```

- 不建议对已推送、已被审查的 PR 分支执行 `rebase + force-push`。除用户明确要求且确认不会影响协作者外，不得 force-push。
- 合并冲突不能只看“文件最终存在”，必须按主题确认保留哪一侧的内容，并在 PR 描述中记录非显而易见的决定。

### 3.2 合并后的完整验证

合并同步提交完成后，至少执行：

```powershell
dotnet build Source/DMSNF/DMSNF.csproj -c Release
python tools/validate_config.py
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj -c Release -p:_MSTestEnableParentProcessQuery=false
powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1
powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1
git diff --check
```

本机没有 testhost 父进程查询权限问题时，`dotnet test` 可不附加 `-p:_MSTestEnableParentProcessQuery=false`。CI 始终使用普通命令，不依赖本地 workaround。

## 4. 合并冲突处理手册

### 4.1 `Assemblies/DMSNF.dll` 二进制冲突

`Assemblies/DMSNF.dll` 是由源码构建出的二进制制品，不是可以按文本挑选一侧的普通文件。发生冲突时：

1. **禁止**使用 `git checkout --ours`、`git checkout --theirs` 或等价的 `git restore --ours/--theirs` 直接解决 DLL。
2. 先解决所有 C# 源码、XML、csproj 和文档冲突，确认工作树中没有冲突标记，并暂存源码/XML 的解决结果。
3. 执行 Release 构建：
   ```powershell
   dotnet build Source/DMSNF/DMSNF.csproj -c Release
   ```
4. 使用仓库脚本重新生成制品：
   ```powershell
   powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1
   ```
5. 校验提交版 DLL 与基于当前源码的 Release 构建一致：
   ```powershell
   powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1
   ```
6. 只有第 5 步通过后，才允许执行 `git add Assemblies/DMSNF.dll`。
7. 不要提交 `Assemblies/DMSNF.pdb`；该文件由 `.gitignore` 忽略，仅作为本地调试符号使用。

构建和校验不通过时，保持 DLL 冲突未解决，继续修复源码或构建环境；不要提交一个“看起来合并成功”的随机二选一 DLL。

### 4.2 文档删除与 `main` 修改冲突

当当前分支删除文档，而 `main` 更新了同一文档时：

1. 用 `git show origin/main:<path>` 查看 `main` 最新版本，不要只看冲突提示。
2. 判断该文档是否需要保留、归档或合并后再删除。
3. 需要归档时，优先归档到仓库内明确的 `Docs/archive`；如项目决定使用仓库外的 `D:\PJ\新边疆` 归档，必须在 PR 描述中写明外部归档位置和可追溯说明。
4. 删除决定必须在 PR 描述中记录，包括删除原因、是否已归档、是否已迁移关键内容。
5. 合并完成后确认文档路径和引用都已更新，避免留下指向已删除文件的链接。

### 4.3 自动合并文件必须人工复核

Git 自动合并成功不等于语义正确。以下文件发生自动合并时必须人工检查：

- `CHANGELOG.md`：检查是否有重复条目、丢失段落、错误版本号和顺序错乱。
- `Source/DMSNF.Tests/DMSNF.Tests.csproj`：检查是否同时保留 `main` 和当前分支需要的 `PackageReference`、`Compile Include` 及链接路径。
- 其他 csproj、XML、`.gitignore`、`.gitattributes` 和 CI 配置：确认合并结果仍满足双方意图。

至少执行：

```powershell
git diff --check
git diff --cached -- CHANGELOG.md Source/DMSNF.Tests/DMSNF.Tests.csproj
```

必要时用以下命令对比 `main` 版本和当前工作树版本，确认没有漏掉任何一侧的有效条目：

```powershell
git show origin/main:CHANGELOG.md
git show origin/main:Source/DMSNF.Tests/DMSNF.Tests.csproj
```

### 4.4 推荐合并策略

- 已推送并进入审查的 PR 分支默认使用 `git merge origin/main`。
- 不应为了得到“线性历史”而对已推送 PR 使用 rebase 后 force-push。
- 如果分支尚未推送且用户明确要求，才可讨论 rebase；仍不得 force-push 已共享分支。
- 冲突解决、源码构建、DLL 重建和验证必须作为同一次合并处理的一部分完成。
- 合并同步后重新运行本文第 3.2 节的完整验证，不能只运行发生冲突的单个测试。

## 5. 二进制文件管理

### 5.1 `.gitattributes` 的作用边界

根目录 `.gitattributes` 将 `*.dll` 和 `*.pdb` 标记为 `binary`：

```gitattributes
*.dll binary
*.pdb binary
```

这只会避免 Git 把 DLL/PDB 当作文本做行级 diff 或文本合并，不会让两个并发修改的 DLL 自动合并，也不会消除构建环境差异。DLL 冲突仍必须通过解决源码冲突、重新构建和脚本校验来处理。

### 5.2 当前策略

- `Assemblies/DMSNF.dll` 是被跟踪的构建产物；修改源码后如需更新，必须用 `tools/rebuild-dll.ps1` 生成并提交。
- 不得手工编辑或直接替换 DLL。
- `Assemblies/*.pdb` 不提交。
- 功能 PR 若没有改动会影响 DLL 的源码/依赖，不应为了“刷新二进制”而提交无关的 DLL 变化。
- PR 审查时应同时检查源码和 DLL 是否来自同一次成功的 Release 构建。

### 5.3 长期可选项（需用户批准）

为避免二进制文件长期制造冲突，后续可选择：

1. 功能 PR 不再提交 `Assemblies/DMSNF.dll`，改由 release/main 工作流统一生成并发布；或
2. 使用 CI release artifact，或单独发布分支承载构建产物。

这些方案会改变现有发布习惯和 CI，需要单独立项并获得用户明确批准。本次治理不删除已跟踪 DLL，不迁移 Git LFS，不重写历史。

## 6. 未跟踪文件与 ignore 管理

- 禁止使用 `git add -A`、`git add .` 等宽范围暂存命令；只暂存明确审查过的路径。
- 暂存前后都要检查：
  ```powershell
  git status --short
  git diff --cached --name-only
  ```
- 未跟踪文件按三类处理：
  1. **正式设计文档**：移动到 `Source/DMSNF/Docs/` 等明确文档目录，更新引用，并在独立 `docs/*` PR 中提交。
  2. **明确生成物**：使用精确路径或必要的最小目录规则加入 `.gitignore`，并注明来源；不要使用过宽的 `*.html`、`*.svg`、`*.md` 规则。
  3. **归属不明**：停止处理并询问用户，不要删除、移动、忽略或暂存。
- 不得为了“让 `git status` 变干净”而删除或忽略未知未跟踪文件。
- 审查资料、草稿和一次性截图如属于本地工作文件，应放在仓库外的个人目录；确需长期保留的项目文档才进入仓库。

## 7. 快速检查清单

提交 PR 前：

- [ ] 分支从 `origin/main` 创建，目标分支是 `main`。
- [ ] 一个 PR 只含一个主题。
- [ ] 没有误提交未跟踪文件或本地调试文件。
- [ ] 自动合并的 `CHANGELOG.md`、`DMSNF.Tests.csproj` 已人工复核。
- [ ] 若改动源码，Release 构建、DLL 重建和 DLL 校验均通过。
- [ ] `git diff --check` 通过。
- [ ] 没有 force-push，没有未经确认的分支/worktree 删除。

合并后：

- [ ] 从 `origin/main` 合入 PR 分支并解决冲突。
- [ ] 完整构建、配置校验、测试、DLL 校验通过。
- [ ] PR #23 等旧分支清理只在确认无独有提交且用户同意后执行。
