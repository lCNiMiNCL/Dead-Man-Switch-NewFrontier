# DMSNF 构建说明（协作版）

## 1) 依赖 DLL 放置规则

**`Libs/` 下的参考 DLL 不随仓库分发**，因为其中游戏程序集受 RimWorld EULA 限制。依赖的期望版本与 SHA256 记录在 [`tools/rimworld-baseline.json`](../../tools/rimworld-baseline.json)（唯一事实来源，不含任何 DLL）。首次拉取后，使用本机合法安装的 RimWorld 1.7 与已订阅的 Harmony 创意工坊模组，运行同步脚本把 DLL 复制到固定位置（`Libs/**/*.dll` 已被 `.gitignore` 忽略）：

```powershell
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1

# 可选：显式指定路径或设置对应的环境变量
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1 `
  -RimWorldDir "<RimWorld 安装目录>" `
  -WorkshopDir "<创意工坊 294100 目录>"
```

脚本按原有目录布局复制，`DMSNF.csproj` 中的 `<HintPath>` 不需要改动：

- `Source/DMSNF/Libs/0Harmony/0Harmony.dll` — 来自 Harmony 1.7（brrainz.harmony 创意工坊 `1.7/Assemblies/`）
- `Source/DMSNF/Libs/RimWorld/Assembly-CSharp.dll` — 来自 RimWorld 1.7 游戏根目录
- `Source/DMSNF/Libs/UnityStubs/UnityStubs.dll` — 1.7 的 Unity 兼容层（游戏根目录）
- `Source/DMSNF/Libs/Waylith/Waylith.dll` — 1.7 引擎程序集（游戏根目录）
- `Source/DMSNF/Libs/Waylith/Waylith.UnityCompat.dll` — 1.7 引擎兼容层（游戏根目录）

各程序集当前版本以 `tools/rimworld-baseline.json` 为准，并在 §1.5 版本要求中概述。

> 1.7 起不再使用 Unity 的拆分模块（`UnityEngine.*.dll`）；这些文件在 RimWorld 1.7 目录中已不存在。
> 游戏根目录的 4 个程序集必须来自同一游戏构建，更新时用脚本一次性同步，不要只替换其中一个。
> 若后续新增依赖，也统一放在 `Source/DMSNF/Libs/<PackageName>/` 下，并在对应目录放 `.gitkeep` 占位。
> 移除依赖时，同步删除 csproj 中的 `<Reference>` 节点与 `Libs/` 下对应目录。
> **任何情况下都不要提交 `Libs/**/*.dll`，也不要使用 `git add -f` 绕过忽略规则。**

### Fortified Features Framework（外部前置，不内置）

- Fortified **不在 `Libs/`、不在 Git、不在发布包**。运行游戏时仍需玩家单独安装 `AOBA.Framework`（1.7）；`About/About.xml` 保留该外部 mod 依赖。
- 构建时必须在本机已安装 Fortified Features Framework。`tools/sync-libs.ps1` 会定位 `3498575851` 创意工坊模组，并把 `1.7/Assemblies/Fortified.dll` 的**本机绝对路径**写入被忽略的 `Source/DMSNF/Fortified.local.props`；`DMSNF.csproj` 导入该文件后以 `<HintPath>` 外部引用，**不复制 DLL**。该 props 文件不得提交。
- 不使用同步脚本时，也可设置环境变量 `RIMWORLD_FORTIFIED_DLL`，或向 MSBuild 传入 `-p:FortifiedReferencePath=<Fortified.dll 路径>`。
- 缺少外部引用时构建会在 `EnsureFortifiedReference` 目标处失败并给出明确提示；不会退回从仓库读取 Fortified DLL。
- Fortified 的类型/成员/反射目标使用面与升级检查项见 [`Source/DMSNF/Docs/Fortified_Interop_Inventory.md`](Docs/Fortified_Interop_Inventory.md)；游戏启动时会对清单中的 12 个反射目标做一次存在性自检。

### 依赖基线、预检与升级流程

- 唯一事实来源是 `tools/rimworld-baseline.json`：记录 `Version.txt`、4 个游戏程序集的 FileVersion/ProductVersion/SHA256、Harmony 的模组版本/程序集版本/哈希、Fortified 1.7 的 ProductVersion/哈希。文件内不含任何二进制 DLL。
- `tools/sync-libs.ps1` 会先读取基线并逐项比对版本与 SHA256；**只有全部匹配才会复制到 `Source/DMSNF/Libs/`**，Fortified 仍只写外部引用路径、不复制。任一项不匹配立即失败，并指出具体是哪一个依赖的哪一项不匹配；此时不会修改已有的 `Libs/` 或 `Fortified.local.props`。
- `tools/sync-libs.ps1 -VerifyOnly` 是只读预检：同时检查本机依赖、`Libs/` 中的副本以及构建会解析到的 Fortified 外部引用是否都等于当前基线。`verify-all.ps1`、`rebuild-dll.ps1`、`check-committed-dll.ps1`、`verify-deterministic.ps1` 在构建前都会先调用它；不匹配即停止并提示先运行同步。
- Fortified 引用的覆盖优先级：`-p:FortifiedReferencePath=...`（命令行最高） > 环境变量 `RIMWORLD_FORTIFIED_DLL` > 被忽略的 `Fortified.local.props`（由同步脚本生成） > 明确失败。
- 官方 1.7 小版本更新或 Harmony/Fortified 更新后：更新 `tools/rimworld-baseline.json` 与相关文档 → 运行 `tools/sync-libs.ps1` → 重新构建 → 运行 `tools/rebuild-dll.ps1` 并提交新的 `Assemblies/DMSNF.dll`。不要用未记录的旧 DLL 或只替换其中一个游戏程序集。

## 1.5) 版本要求

- **RimWorld**：1.7（当前基线 `1.7.5041 rev1065`，`Assembly-CSharp` `1.7.9846.31964`；以 `tools/rimworld-baseline.json` 为准）
- **.NET**：10（csproj 中 `<TargetFramework>net10.0</TargetFramework>`）
- **.NET SDK**：10.0.302（由根目录 `global.json` 固定，`rollForward` 为 `latestPatch`）
- **Harmony**：3.0.5.0（程序集版本 3.0.0.0，ProductVersion `3.0.0.0-rc.11+dbf4b152...`，与 RimWorld 1.7 的 brrainz.harmony 一致；以基线文件为准）
- **Fortified Feature Framework（外部前置，不内置）**：1.7 版（AOBA.Framework，`1.0.0+5a9b2b048c110c1fd56467207a9f97a68442f0cb`）；DLL 不进入 Libs、Git 或发布包
- **UnityStubs / Waylith**：随当前游戏版本同步更新（当前基线 `UnityStubs 1.0.0+957eb954`，`Waylith / Waylith.UnityCompat 1.0.0+f624e02c`；以基线文件为准）
- **IDE 建议**：Visual Studio 2022 / Rider 2023.3+ / VS Code + C# Dev Kit

### 1.6) 没有游戏安装的机器能做什么

- **可以**：运行静态配置校验（`python tools/validate_config.py`）、运行纯逻辑单元测试（`dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj`；该测试工程只链接纯逻辑源码，不引用游戏 DLL）、代码格式检查，以及 GitHub 托管 runner 上的 `checks` 全部步骤。
- **不能**：构建主程序集 `Source/DMSNF/DMSNF.csproj`。它需要 4 个游戏程序集、Harmony 与 Fortified 的编译期引用；缺少这些引用时 `EnsureFortifiedReference` 会明确失败，且绝不会回退到仓库内置副本。
- **提交版 DLL 的约束**：`Assemblies/DMSNF.dll` 必须能由当前基线（`tools/rimworld-baseline.json`）对应的参考集，通过 `tools/rebuild-dll.ps1` 重建，并由 `tools/check-committed-dll.ps1` / 自托管 CI 校验 hash。

## 2) 本地环境要求

项目不再依赖 `RIMWORLD_MANAGED_DIR` 或 `Directory.Build.props`。
拉取仓库后，先按第 1 节运行 `tools/sync-libs.ps1`，把本机游戏与 Harmony 中的参考 DLL 同步到 `Libs`，并为外部 Fortified 生成本地引用文件，再直接编译。只做预检可运行 `tools/sync-libs.ps1 -VerifyOnly`；它不会写入任何文件。

> `Libs/` 下的 DLL 不再随仓库提交；若缺失，重新运行 `tools/sync-libs.ps1`。
> 脚本需要本机已安装 RimWorld 1.7、订阅 Harmony（2009463077），并已安装外部 Fortified Features Framework（3498575851）。Fortified 只用于生成本机引用路径，不会被复制。缺少任一来源时脚本会明确报错。

IDE 配置建议：
- VS：「工具 → 选项 → 文本编辑器 → C# → 制表符」建议设为「插入空格」，大小 4（项目主流风格）
- Rider：「Settings → Editor → Code Style → C# → Tabs and Indents」同上

## 2.5) 常见构建问题排查

- **错误：找不到 `Assembly-CSharp.dll`**
  - 运行 `powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1`，确认 `Libs/RimWorld/Assembly-CSharp.dll` 已生成
- **错误：依赖基线校验失败 / 指出 FileVersion、ProductVersion 或 SHA256 不匹配**
  - 若提示本机依赖不匹配：确认本机 RimWorld/Harmony/Fortified 是否为基线版本；若官方已更新，按“依赖基线、预检与升级流程”更新 `tools/rimworld-baseline.json`、文档并重建 DLL
  - 若提示 `Libs` 或 Fortified 外部引用不匹配：先运行 `tools/sync-libs.ps1`（不带 `-VerifyOnly`）同步，再重试
- **错误：找不到 `UnityStubs` / `Waylith`**
  - 1.7 的 Unity 类型在 `UnityStubs.dll`，引擎类型在 `Waylith.dll`；运行 `tools/sync-libs.ps1` 从游戏根目录同步
- **错误：`EnsureFortifiedReference` / 找不到 Fortified 类型**
  - 确认本机已安装 Fortified Features Framework 1.7，并重新运行 `tools/sync-libs.ps1` 生成（被忽略的）`Source/DMSNF/Fortified.local.props`
  - 或设置 `RIMWORLD_FORTIFIED_DLL`，或向 `dotnet build` 传入 `-p:FortifiedReferencePath="<Fortified.dll 路径>"`
- **错误：找不到类型或命名空间 `DMSNF.ColonialOffice`**
  - SDK 风格项目默认包含 `Source/DMSNF/` 下所有 `.cs`；确认文件确实位于该目录内，且文件名/命名空间正确
- **编译成功但游戏内报错**
  - 默认构建输出到 `bin/<Configuration>/`；需要更新提交版 DLL 时执行 `tools/rebuild-dll.ps1`
  - 确认 RimWorld 启动时加载了本模组的 `Assemblies/DMSNF.dll`
- **单元测试提示 testhost 无法查询父进程或父进程权限异常**
  - 仅在本机环境执行 `dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj -p:_MSTestEnableParentProcessQuery=false`，或使用 `tools/verify-all.ps1 -DisableMSTestParentProcessQuery`
  - CI 继续使用不带该参数的普通 `dotnet test` 命令

## 2.6) CI 与公开仓库

- GitHub 托管 runner 无法获得游戏 DLL：`.github/workflows/ci.yml` 的 `checks` job 在 `windows-latest` 上运行单测、配置校验、格式检查，以及“`Libs` 下 DLL、任意位置的 `Fortified.dll` 与 `Fortified.local.props` 不得被 Git 跟踪”的守卫。它是 `main` 分支保护要求的必需检查上下文。`checks` **不编译模组源码**，涉及 C#/XML/Def 的改动请在本机先跑 `tools/verify-all.ps1`。
- 完整编译与发布在自托管 runner 上运行：`.github/workflows/ci.yml` 的 `build` job（同仓库分支的 push 与受信任 PR）、`.github/workflows/build.yml`（手动触发）与 `.github/workflows/release.yml`（tag / 手动触发），需要标签 `self-hosted`、`windows`、`rimworld`；该机器须安装 RimWorld 1.7、订阅 Harmony，并安装外部 Fortified Features Framework。workflow 会在构建前执行 `tools/sync-libs.ps1` 同步并校验依赖基线，再执行 `-VerifyOnly` 只读复检；Fortified.dll 不纳入仓库。
- 若自托管 runner 尚未注册，`ci.yml` 的 `build` job 会等待 runner；注册前请在本机执行 `tools/verify-all.ps1`（完成 Release 构建、DLL 一致性、单测、配置校验、确定性构建；格式检查失败仅提示）完成完整验证，并在 runner 注册后将 `build` 设为 `main` 的必需检查；发布打包用 `tools/package-release.ps1`，流程见 [Docs/RELEASE.md](Docs/RELEASE.md)。
- 自托管 runner 仅处理受信任触发（同仓库分支的 push / PR、手动触发与 tag），不处理 fork 的 pull request；不要把自托管 runner 直接暴露给不受信任的 PR 代码。
- `ci.yml` 的 `checks` 守卫禁止 Git 跟踪除 `Assemblies/DMSNF.dll` 外的任何 DLL、任何 `.pdb` 与 `Fortified.local.props`；`release.yml` 在打包后强制检查包内不含 `Fortified.dll`、`Libs` 下的 DLL、任何 `.pdb`，且除 `Assemblies/DMSNF.dll` 外不得包含其他 DLL。停止跟踪只影响之后的提交；公开仓库前必须确认整个 Git 历史中都不含 `Source/DMSNF/Libs` 下的 DLL 或任意位置的 `Fortified.dll`；本仓库已按干净历史重建，后续不得把这些文件重新提交。

### 2.7) 迁移分支的 DLL 约定

> `feat/space-project-research`、`feat/colonial-office-ui-rework` 与 `wip/space-project-research-local` 的重放历史中，部分中间提交仍带有迁移前的 `Assemblies/DMSNF.dll` 快照，没有逐提交重建。**以各分支 tip 的 DLL 为权威**：它必须由当前基线经 `tools/rebuild-dll.ps1` 重建，并通过 `tools/check-committed-dll.ps1` / `tools/verify-all.ps1`（或自托管 CI）。需要构建、对照或排查回归时请使用 tip，不要用中间提交的二进制判断行为；若未来要求逐提交一致，需单独批准历史重写方案。

## 3) 编译输出

Debug/Release 默认输出到：

- `bin/Debug/`
- `bin/Release/`

发布/提交时执行 `tools/rebuild-dll.ps1`，它会将 Release DLL 复制到 RimWorld Mod 标准目录：

- `Assemblies/DMSNF.dll`

> 开发期使用 Debug 配置（含可移植调试符号）；发布前切换为 Release 配置（优化 + 不带 PDB）。
> 切换配置在 IDE 的生成配置下拉框（VS：工具栏；Rider：右上角）。

工程化辅助脚本（位于仓库根目录 `tools/`）速查；完整参数、testhost 绕过方式与每条命令的说明见 [CONTRIBUTING.md](../../CONTRIBUTING.md#常用命令)：

```powershell
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1             # 同步本机参考 DLL 与外部 Fortified 引用
powershell -ExecutionPolicy Bypass -File tools/sync-libs.ps1 -VerifyOnly # 只读预检依赖基线
powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1          # 重建并提交 DLL
powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1  # 校验仓库 DLL 与本地 Release 构建一致
powershell -ExecutionPolicy Bypass -File tools/verify-deterministic.ps1 # 校验确定性构建
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1           # 本地完整验证（含确定性构建；范围见 §2.6）
powershell -ExecutionPolicy Bypass -File tools/package-release.ps1 -Tag vX.Y.Z  # 本机打出发布包
python tools/validate_config.py                                          # XML / DefOf / 翻译键 / LoadFolders 校验
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj                        # 纯逻辑单元测试
dotnet format Source/DMSNF.Tests/DMSNF.Tests.csproj --verify-no-changes  # 校验测试项目格式
```

## 4) 调试符号文件（PDB）

Debug 构建会生成：

- `bin/Debug/DMSNF.pdb`

执行 `tools/rebuild-dll.ps1 -Configuration Debug` 时会同步复制到：

- `Assemblies/DMSNF.pdb`

这是调试符号文件，用于异常堆栈定位；开发期可保留在本地，但默认不提交到仓库；仓库通过 `.gitignore` 中的 `Assemblies/*.pdb` 规则忽略该文件。

> 若需在玩家环境排查问题，可临时携带 PDB，但勿提交到仓库。
> 提交前确认 `.gitignore` 中 `Assemblies/*.pdb` 规则生效（`git status` 不应出现 pdb 文件）。
