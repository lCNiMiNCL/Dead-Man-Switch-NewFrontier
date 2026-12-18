# DMSNF 适配 RimWorld 1.7 正式版实施规划（待审批）

> **规划状态**：规划草案 v1.0。本文只做规划，不修改代码、不提交、不新建分支。等待审批后，按第 5、7 节的阶段与分支流程执行。
>
> **输入依据**：`DMSNF_RimWorld1.7_正式版适配审查与改进建议.md`（414 行；下文简称“审查文档”，按其中的 A1–A4、B1–B3、P0–P2 编号引用）。
>
> **仓库基线**：`D:\ModDev\NewFrontier-dev`，当前分支 `feat/space-project-research`，HEAD `9fca0f2`。
>
> **版本口径**：RimWorld 正式版 `1.7.5041 rev1065`；`Assembly-CSharp.dll` FileVersion `1.7.9846.31964`；运行时 `.NET 10.0.15-waylithclr.dev`。与审查文档口径一致，不把 1.6、1.7 预览版或开发版算入。

---

## 0. 评审摘要（先看这一页）

1. **本次工作不是从 1.6 重新做迁移。** 审查文档已确认：当前源码在 1.7.9846 参考集下 Release 构建 **0 warning / 0 error**，145 个单测通过，XML/Def/类引用/贴图校验通过（审查文档 §1.2）。真正的剩余工作集中在：
   - **A1（高）**：1.7 的 `Thing.DoTick()` 已独立调用 `TickInterval()`，DMSNF 的 Fortified 手动推进补丁会造成**工作量重复推进**，并在非自动化工作台上**跳过 Fortified 的 `Tick()`**；
   - **A2/A3/A4（中）**：DefInjected 目录名失效、Fortress Industrial 对 Citadel 的无条件引用、以及参考集/已提交 DLL 仍停留在 1.7.9833；
   - **B1/B2（低）**：依赖链接与注释/文档过期；
   - **P2-3**：把静态核对变成可复跑的校验与 smoke 清单；
   - **10 项待实机验证**（审查文档 §2.3）尚不能由静态结论替代。
2. **推荐路线**：增量修复（路线 A），不重做迁移。总工程量约 **28.5–50.5 人时（3.6–6.3 人日；含 20% 缓冲约 4.3–7.6 人日）**，不含等待外部 1.7 可选 mod 的停滞时间。
3. **A1 是唯一会改变运行时结果的问题，必须最先处理**；A4 的“同步 1.7.9846 参考集”是全部 C# 改动的构建前提，建议提前到 M0 做“基线同步”，最终重建与文档对齐放在代码冻结后。
4. **分支与交付是本次不可回避的非代码阻塞项**：当前本地有 4 条分支、3 个 worktree；`origin` 指向已归档仓库；新公开仓库只有 `main` 且其 tip 与本地 `main` 不同。详见第 7、8、9 节，需要你确认交付仓库与历史策略后才能做最终清理。
5. **本文末尾有 10 个开放问题**（第 9 节），其中 Q1–Q4 是开工前必须决定的阻塞项。

---

## 1. 约束、假设与规模

### 1.1 硬约束

| 编号 | 约束 | 说明 |
|---|---|---|
| C1 | 本次只输出规划 | 不改代码、不提交、不建分支、不动远端；本文件是唯一新增的规划文档 |
| C2 | 目标版本唯一 | 只适配本机正式版 1.7.5041 / Assembly-CSharp 1.7.9846.31964；不做 1.6 兼容，不做 1.7 预览版 |
| C3 | 最终只保留一条 `main` 分支 | 本地与最终交付仓库均只保留 `main`；远端清理必须先获得明确批准（`Repository_Workflow.md` §2.3） |
| C4 | 严格遵守既有许可与发布规则 | `Source/DMSNF/Libs/**/*.dll` 不入库；`Fortified.dll` 不内置、不打包；发布包不含参考 DLL |
| C5 | 实机验收不可省略 | 静态编译、单测、XML 校验都不能替代游戏内加载、Harmony、UI 与工作台行为验证 |
| C6 | 不以旧副本或旧日志作证据 | 游戏 Mods 目录中的 DMSNF 是旧 checkout；2026-12-16 19:11 的 Player.log 是旧会话，均不能作为本次验收依据 |
| C7 | 不夹带新功能 | 本次只做审查文档列出的适配、修复、验证与收口；SpaceProject 等已有功能不作为新开发范围 |

### 1.2 关键假设（需在开工前确认，见第 9 节）

1. **A-1**：当前分支 `feat/space-project-research` 的 HEAD `9fca0f2` 是本次适配的内容基线——审查文档正是基于它做的审查；默认假设它并入 `main` 后成为最终内容。
2. **A-2**：以本机已安装正式版 `1.7.5041 rev1065 / 1.7.9846.31964` 作为唯一构建与验收基线，不锁定 1.7.9833。
3. **A-3**：执行期允许启动游戏、部署一个隔离测试副本、使用可丢弃存档做 smoke；不覆盖用户正常存档（需另行确认操作方式）。
4. **A-4**：CE、VFE Power/Production、VEF Core 的 1.7 版本当前不可用，核心交付不因它们阻塞；它们在验收矩阵中标记为“未验证/不承诺”，除非你能提供 1.7 版本。
5. **A-5**：工作量估算按一名熟悉本仓库的开发者（辅以 AI 工具）估算，含代码、构建、文档与验证；不含外部 mod 发布等待时间。

### 1.3 规模与现状量级

| 对象 | 当前规模/状态 | 依据 |
|---|---|---|
| 主工程 C# | 约 227 个 `.cs`、约 3.6 万行；另有 17 个测试文件 | 本规划复核统计（排除 `bin`/`obj`） |
| 数据/资源 | 审查文档记录：106 个 XML、265 个 def、1104 个 Keyed、711 个 Translate、248 个 DefInjected 标签、403 个类引用、120 个 PNG；无自定义 shader / AssetBundle / DDS | 审查文档 §1.2、§1.4 |
| 构建产物 | 单一 `Assemblies/DMSNF.dll`（644,096 B）；当前分支 Release 构建 0 warning / 0 error；145 个单测通过 | 审查文档 §1.2 |
| 待处理条目 | 6 个确认问题（A1–A4、B1–B2）、1 个“无需改动”的弃用扫描结论（B3）、10 项待实机验证、1 组复跑校验建议（P2-3） | 审查文档 §2、§3 |
| 版本漂移 | 仓库参考集 `1.7.9833.26819`；本机正式版 `1.7.9846.31964`；重建 DLL 与已提交 DLL hash 不同 | 审查文档 §2.1 A4；本规划复核一致 |
| Git 拓扑 | 本地 4 条分支（`main`、`feat/space-project-research`、`feat/colonial-office-ui-rework`、`legacy/1.6`）、3 个 worktree；公开仓库只有 `main`，归档仓库有 4 条分支 | 本规划 `git branch/worktree`、`gh api` 复核（2026-12-18） |

---

## 2. 总体结论与路线选择

### 2.1 审查结论的结构化理解

| 审查条目 | 是否 1.7 新引入的问题 | 性质 | 是否改变运行时结果 |
|---|---|---|---|
| A1 / P0-1 | **否**：1.6 的 `Thing.DoTick()` 采用同样的“先 `Tick()`、再 `TickInterval(tickDelta)`”调度；这是既有 workaround 在 1.7 正式版下继续造成的错误 | 运行时正确性 | **是**（工作量/燃料重复，跳过其他 Fortified 台 Tick） |
| A2 / P1-1 | **否**：语言加载器按目录名解析 Def 类型的规则在 1.6 已存在；`RetrofitDef` 目录是遗留，`AerospaceActivityDef` 是 SP-001 命名空间重排后漂移 | 本地化加载 | 否（英文标签回退中文，启动日志报错） |
| A3 / P1-2 | **否**：条件补丁没有按 Citadel 是否启用来加载/判断 | 可选 mod 组合正确性 | 条件性日志错误与无效设施链接 |
| A4 / P1-3 | **是**：1.7 正式版小版本从 9833 更新到 9846，仓库的参考集、DLL、文档未跟上 | 构建/发布基线 | 否（但 CI/发布门禁会失败） |
| B1 / P2-1 | 是（DMS Core 1.7 工坊条目变更） | Mod 元数据 | 否 |
| B2 / P2-2 | 间接（1.7 目录与外部 Fortified 架构的文档未同步） | 维护性 | 否 |
| B3 | 否（1.7 弃用/移除 API 扫描通过） | 验证结论 | 否 |

> 这说明本次适配的重心是**“在已完成的 1.7 迁移上修正确性缺陷、对齐正式版基线、补实机证据”**，而不是重新处理 net10/Harmony/加载目录等大迁移。

### 2.2 实施路线对比

| 维度 | 路线 A：增量修复 + 基线锁定（推荐） | 路线 B：从 `legacy/1.6` 重新迁移到 1.7 | 路线 C：只补文档与验证，不改代码 |
|---|---|---|---|
| 复杂度 | **低–中**：复用当前 net10.0、Harmony 3、1.7 加载目录与引用配置；只处理 A1–A4/B1–B2 | **高**：重新做目标框架、程序集替换、nullable 清理、Harmony 3、Def/语言/资源迁移 | 低 |
| 可维护性 | **高**：逐条消除历史补丁、补上自动校验与 smoke 清单，后续可重复 | 中：重建后仍需补同样的验证与基线锁定 | **低**：A1 等缺陷长期保留，注释继续误导 |
| 性能 / 行为正确性 | **高**：A1 修复后工作量与燃料由引擎一次推进；恢复 Fortified `Tick()` 的供电/拉料/特效 | 取决于重建质量，回归面更大 | **低**：自动化台约 2 倍推进、其他 Fortified 台 Tick 被跳过 |
| 迁移成本 | **低–中**：约 3.6–6.3 人日（含验证） | 高：数人周，且要重跑全部兼容矩阵 | 低，但技术债与发布风险持续 |
| 团队门槛 | **低**：现有工具链（dotnet 10.0.302、sync/rebuild/validate/CI）可直接使用 | 高：需完整掌握 1.6→1.7 迁移细节与外部依赖 | 低 |

**推荐：路线 A。** 理由：当前源码已经以 1.7.9846 验证过可编译、关键 Harmony/反射目标存在（审查文档 §1.2）；重做迁移成本高且不会消除 A1/A2/A3 这类运行期/补丁问题。路线 C 明确不可接受，因为 A1 会让工作台产出与燃料消耗偏离设计，并影响硬依赖 DMS Core 的 Fortified 台。

### 2.3 关键实现取舍（建议在审批时一并确认）

| 决策点 | 方案 A（推荐） | 方案 B（备选） | 推荐理由 |
|---|---|---|---|
| A1 清理范围 | 删除手动 `TickInterval` 全部路径：去掉 `Tick()` 前缀、Rail 手动推进、失效 delegate/工具方法；Rail 只负责 StartBill/Finish 状态转换 | 只删除 Harmony 注册和 Rail 调用，保留 `TickIntervalAction`/`TryAdvancePreparedBill` 供诊断 | 方案 A 无死代码、不会再被误用；已确认无其他调用点（见 WI-01）。方案 B 需在 `ValidateReflection`/注释中永久解释“不要调用” |
| A3 修复位置 | 将两个 `FT_transformer` 操作移入 Citadel 条件目录（现有 `FortressCitadel.xml`），并加 Def 存在性条件 | 保留在 Fortress Industrial 补丁中，给 `<li>` 加 `MayRequire` 或外层 `PatchOperationConditional` | 方案 A 使加载条件与提供者一致，避免“Fortress Industrial 单独启用时报错”；顺带覆盖 Citadel-only 组合。方案 B 改动更小，但仍把 Citadel 引用留在 Fortress Industrial 目录中 |
| A4 参考集策略 | 在 `tools/rimworld-baseline.json` 固定版本基线，`sync-libs.ps1`/CI 校验并在不匹配时给出明确失败信息；官方更新时显式改基线并重建 | 不固定基线，始终使用本机最新 1.7 | 自托管 runner 会随 Steam 自动更新，不固定会让已提交 DLL 的 hash 门禁无解释地失败；固定基线使“游戏更新→重建→更新文档”成为明确流程 |

---

## 3. 1.7 正式版技术变更与 DMSNF 应对

> 证据口径：优先使用本机正式版程序集、`Version.txt`、`runtimeconfig.json` 和反编译结果；仓库文件用于确认现状。**本次环境未找到可引用的 RimWorld 1.7 官方手册页面，因此关键 API/行为判断不依赖记忆或手册转述，而以本机正式版反编译为第一手依据；RimSearcher 仅辅助查询已导出的 Def 快照。** 详细来源见第 10 节。

| 适配维度 | 旧目标（1.6） | 1.7 正式版 | 破坏性/影响 | DMSNF 应对与现状 | 依据 |
|---|---|---|---|---|---|
| 运行时与目标框架 | `net48`，.NET Framework | `net10.0`，Waylith CLR（`10.0.15-waylithclr.dev`） | 必须重编；net48 产物不再作为源码构建基线 | `DMSNF.csproj` 已改为 `net10.0`、`LangVersion 12.0`、`Nullable enable`；**已完成** | `legacy/1.6` csproj；当前 csproj；`RimWorld.runtimeconfig.json`；审查文档 §1.1 |
| 游戏程序集与 Unity 兼容层 | 拆分 `UnityEngine.*.dll` 模块 + 1.6 `Assembly-CSharp` | 游戏根目录 4 个程序集：`Assembly-CSharp`、`UnityStubs`、`Waylith`、`Waylith.UnityCompat`；不再有拆分 Unity 模块 | 引用集必须整体替换；旧 UnityEngine 模块不存在 | csproj 已引用 4 个游戏程序集；`sync-libs.ps1` 从本机同步；未发现 `NVorbis`、`RuntimeAudioClipLoader`、`Mono.*`、`UnityEngine.Jobs` 等移除引用；**已完成**，待 A4 同步到 9846 | 当前 csproj；`sync-libs.ps1`；审查文档 §1.2、B3；本规划复核 DLL 版本 |
| Harmony | 1.6 时期 Harmony 2.x（历史评估记录 2.3.3） | Harmony 3：模组 3.0.5.0 / 程序集 `3.0.0.0-rc.11` | 引用与运行时语义变化；Harmony 3 的严格化与 `PatchAll` 单点失败行为需实机确认 | csproj 已引用 3.0.0.0-rc.11；审查文档逐一反射核对关键目标存在；**运行时注册尚未实机验证** | 历史迁移评估 §0；当前 csproj/CHANGELOG；审查文档 §1.2；本机 Harmony `About.xml` |
| Mod 元数据与加载路径 | `supportedVersions` 为 1.6；`LoadFolders.xml` 为 `<v1.6>`；内容在 `1.6/` | `supportedVersions` 为 1.7；`<v1.7>`；内容在 `1.7/`；可选联动目录按 `IfModActive` 加载 | 不再匹配 1.6；目录命名与加载节点必须为 1.7 | `About/About.xml`、`LoadFolders.xml` 已切换到 1.7；可选 mod 目录均存在；**已完成**；本次只支持 1.7，不做双版本 | `About/About.xml`、`LoadFolders.xml`、`legacy/1.6` 同名文件；审查文档 §1.1、§1.3 |
| Def/XML 字段、枚举与交叉引用 | 1.6 类型表 | 1.7 类型表（字段、枚举、交叉引用按 1.7 程序集校验） | 旧字段/类名可能在加载期失效 | 审查文档静态核对：2636 个字段 0 未知、交叉引用 0 未解析、ParentName 全部存在、403 个类引用可解析；**静态通过**；A2/A3 修正后需复跑 | 审查文档 §1.2、§2.3 |
| 运行时 Tick 调度 | `Thing.DoTick()` 先调用 `Tick()`，再按 update rate 独立调用 `TickInterval(tickDelta)`（1.6 已如此） | 同一调度在 1.7 仍成立；Fortified 1.7 的 `Tick()` 负责供电/拉料/特效，`TickInterval(delta)` 负责扣工作量与耗燃料 | **A1 根因**：DMSNF 的 `Tick()` 前缀会额外手动调用 `TickInterval(1)`，并对非自动化台返回 false 跳过 `Tick()` | 需按 WI-01 **删除手动推进**；保留 Retrofit 的功耗后处理（`Tick/TickRare/Cancel` Postfix）；**待执行** | 本规划反编译 `Verse.Thing.DoTick`、`Fortified.Building_WorkTableAutonomous.Tick/TickInterval`；审查文档 §2.1 A1 |
| 语言加载与 DefInjected | 加载器按 `DefInjected/<目录名>` 解析 Def 类型；支持标准短名 | 同一规则仍成立（1.7.9846 反编译确认） | 目录名不对应类型时整目录跳过并记错误，英文标签不生效 | 两个 English 目录名错误：`RetrofitDef`、`DMSNF.SpaceResearch.AerospaceActivityDef`；需按 WI-02 重命名并补校验；**待执行** | 本规划反编译 `Verse.LoadedLanguage.LoadData`；审查文档 §2.1 A2 |
| 可选依赖与条件补丁 | 各可选 mod 的 1.6 版本 | DMS Core 1.7、Fortified 1.7、Citadel/Fortress Industrial 1.7 可用；CE 仅 1.6；VFE Power/Production、VEF Core 未安装；Fortified 1.7 复用 1.6 Defs 并叠加 1.7 覆写 | 可选补丁必须以 1.7 目标存在为前提；组合加载会产生条件性交叉引用 | A3 需按 WI-03 修复；CE/VFE/VEF 的可选补丁只能标记未验证；DMSNF 用 `LoadFolders` 的 `IfModActive` 控制加载 | 本机 `workshop/content/294100` 各 `About.xml`/`LoadFolders.xml`；审查文档 §1.2、§2.3 |
| 渲染与 IMGUI | Unity 拆分模块 | UnityStubs/Waylith 兼容层 | 编译通过不等于渲染一致；UI/贴图/粒子需实机检查 | 无自定义 shader/AssetBundle/DDS，仅 120 个 PNG；计划在 M5 实机检查 ColonialOffice、SpaceProject 窗口与发射台/试车台 | 审查文档 §1.2、§2.3；资源统计 |
| 构建与发布基线 | 仓库参考集 `1.7.9833.26819` | 当前正式版 `1.7.9846.31964`；仓库 DLL 与 9846 重建产物 hash 不同 | CI/发布校验 `check-committed-dll` 会失败；旧 DLL 仅因宽松绑定可能可加载，不能当已验证 | A4 需同步 Libs、重建并提交 DLL、更新版本文档、增加基线校验；**待执行** | 审查文档 §2.1 A4；本规划复核 Libs 与游戏 DLL 版本；`sync-libs.ps1` |
| 弃用/移除 API（B3） | — | 以 1.7.9846 参考集 Release + `TreatWarningsAsErrors` 编译 0 warning，无 CS0618；未发现已移除命名空间 | 当前无已知 API 阻断 | 保持 Release 门禁并在每次改动后复跑；**结论已通过，作为回归项** | 审查文档 §2.2 B3 |

**技术结论**：1.7 正式版真正需要 DMSNF 调整的“迁移面”（net10、程序集、Harmony、加载目录、Def/资源）已在当前分支完成大半；剩下的阻断性技术风险主要在运行时行为（A1）和基线漂移（A4）。A2/A3 属于加载/补丁正确性，不是 1.7 的全新破坏。

---

## 4. 审查条目逐项拆解（WBS）

### 4.1 条目—适配点—工作项—优先级总表

| 审查条目 | 优先级 | 对应的 1.7 正式版适配点 | 主要影响面（文件/模块/Def/XML/程序集） | 工作项 | 预估 | 前置依赖 |
|---|---|---|---|---|---|---|
| A1 / P0-1 | **P0** | 运行时 Tick 调度；Fortified 1.7 行为 | `Retrofit/Harmony/HarmonyPatches_Retrofit.cs`；`RailAutomation/JobDriver_OperateAutonomousBench.cs`、`FortifiedBenchOperator.cs`、`Comp_RailWorker.cs`；`Retrofit/Core/FortifiedBenchUtility.cs`；`Assemblies/DMSNF.dll` | WI-01 | 6–10 h | M0（A4a 基线） |
| A2 / P1-1 | **P1** | 语言加载 / DefInjected 目录类型解析 | `1.7/Languages/English/DefInjected/RetrofitDef/`、`.../DMSNF.SpaceResearch.AerospaceActivityDef/`（XML 目录）；`tools/validate_config.py`；新增测试 | WI-02 | 4–6 h | M0 |
| A3 / P1-2 | **P1** | 可选 mod 条件加载 / Def 交叉引用 | `1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressIndustrial.xml`；`1.7/Mods/Fortification Industrial - Citadel/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressCitadel.xml` | WI-03 | 2–4 h | M0 |
| A4 / P1-3 | **P1** | 正式版参考程序集、构建与发布基线 | `Source/DMSNF/Libs/**`（不入库）；`Assemblies/DMSNF.dll`；`tools/sync-libs.ps1`、`check-committed-dll.ps1`、可能新增 baseline 文件；`.github/workflows/*`；`README_build.md`、`CHANGELOG.md`、`Libs/README.md` | WI-04 | 5–8 h | A4a 在 M0；最终重建在 WI-01 代码冻结后 |
| B1 / P2-1 | **P2** | 1.7 依赖入口元数据 | `About/About.xml`、`README.md` | WI-05 | 0.5 h | 无 |
| B2 / P2-2 | **P2** | 仓库维护性与文档的真实性 | `Source/DMSNF/ColonialOffice/Def/MaterielAllowanceTuningDef.cs`、`NewsEntryDef.cs`、`Shell/ColonialOfficeMarqueeText.cs`、`MaterielAllowanceTuning.cs`、`HarmonyPatches_Retrofit.cs`、`Retrofit_Compatibility_Whitelist.txt`、`1.7/Languages/English/DefInjected/ScenarioDef/DMSNF_Scenarios.xml`、`Source/DMSNF/Docs/RIMWORLD_1.7_MIGRATION_ASSESSMENT.md` | WI-06 | 1–2 h | WI-01（注释随代码变化） |
| B3 | — | 1.7 弃用/移除 API 扫描 | 无改动；Release 构建门禁 | 回归项 | 0 | M0/M5 |
| P2-3 | 建议 | 把静态核对转为可复跑校验与 smoke 清单 | `tools/validate_config.py`、`tools/verify-all.ps1`（已有调用）、新增 `tools/check-player-log.ps1`（可选）、`Source/DMSNF/README_build.md` 或新增 smoke checklist | WI-07 | 3–5 h | WI-02 |
| 审查 §2.3 待验证项 | 验收 | 实机加载、运行、UI、跨 mod 联动 | 游戏内，不新增代码（除诊断/测试工具） | WI-08（见第 6 节） | 4–8 h | WI-01–WI-07 |

### 4.2 WI-01（P0）A1：移除 1.7 下重复的 Fortified `TickInterval` 手动推进

**对应条目**：A1、P0-1。**影响模块**：Retrofit、RailAutomation；**影响程序集**：`Assemblies/DMSNF.dll`；不涉及 Def/XML。

**事实依据（本次复核）**：
- 反编译 `Verse.Thing.DoTick()`（`Assembly-CSharp 1.7.9846.31964`，MVID `0632d3566b864384b0f8149388f92765`）确认：`Tick()` 后独立执行 `tickDelta++`、计算 update rate，并调用 `TickInterval(tickDelta)`；与 `Tick()` 是否调用基类无关。
- 反编译 `Fortified.Building_WorkTableAutonomous.Tick()` / `TickInterval(int)`（Fortified 1.7，MVID `12d98f5870e04c969c16834f6b4c97b1`）确认：`Tick()` 负责 250 tick 供电、`TryPullAndStart`、特效；工作量扣减/耗燃料在 `TickInterval()`；`Tick()` 没有调用基类 `Tick`。
- 当前代码存在三处叠加的手动推进：`HarmonyPatches_Retrofit.cs` 第 47 行注册的 `Tick()` 前缀（第 110–146、203–246 行）；`JobDriver_OperateAutonomousBench.cs` 第 245 行 `TickBench`；`FortifiedBenchOperator.cs` 第 15–17 行 → `FortifiedBenchUtility.TryAdvancePreparedBill`。此外 `Comp_RailWorker.cs` 第 275–278 行的“DMS 原生 Fortified 设施不会自跑”判定也不成立。
- 审查文档确认该问题在 `legacy/1.6` 同样存在（不是 1.7 新回归），但当前必须修。

**实现方案（推荐 A，备选 B）**：

- **方案 A（推荐）**：删除全部手动推进路径，让引擎与 Fortified 自身承担 tick：
  - [ ] `HarmonyPatches_Retrofit.cs`：删除第 47 行对 `PatchFortified_WorkTableAutonomous_TickInterval(harmony)` 的注册；删除/停用 `Patch_Fortified_WorkTableAutonomous_TickCallBase` 及其 `Prefix`（不得再手动调用 `TickIntervalAction(__instance, 1)`，也不得对未安装自动化的台返回 false）。**保留** `PatchFortified_WorkTableAutonomous_RetrofitPower` 的 `Tick_Postfix`/`TickRare_Postfix`/`Cancel_Postfix` 与 `PatchCompAffectedByFacilities_*` 补丁。
  - [ ] `JobDriver_OperateAutonomousBench.cs`：删除 `FortifiedBenchOperator.TickBench(bench)` 与手动 `PlayBenchEffecter` 调用；`OperateTick` 只做 `StartBill`/`Finish` 状态转换；台子处于 `prepared` 时不再让机械体原地“演”满时间，直接收工；保留段末 `Finish` 逻辑与门禁。复核 `selfRunning`/`hasSomethingToDo`/`standUntilTick` 的语义。
  - [ ] `FortifiedBenchOperator.cs`：删除/收窄仅服务于手动推进和手动特效的 `TickBench`、`PlayBenchEffecter` 包装（先确认无其他调用点；当前全仓库仅 `JobDriver_OperateAutonomousBench.cs` 调用）。
  - [ ] `Comp_RailWorker.cs`：把“DMS 原生 Fortified 设施不会自跑”的判定改为“任何 `prepared` 的 Fortified 台都由引擎推进；只有 `!prepared`（段末）需要河姆渡 `Finish`”。保留“名单内工作台必须装自动化改装才允许自动派单”的门禁。
  - [ ] `FortifiedBenchUtility.cs`：从 `ValidateReflection` 移除对 `TickIntervalAction` 的强制要求；删除无调用者的 `TryAdvancePreparedBill`（以及若确认无调用者则一并清理 `TryPlayEffecter` / `PlayEffecter` 反射检查，避免误报“自动化不推进”）。
  - [ ] 更新相关注释（这些注释与 B2 的“当前捆绑 Fortified”描述一并处理；若整个 `TickCallBase` 类被删除，B2 中该行注释自然消失，需在 B2 勾选时注明）。
  - [ ] 全仓搜索 `TickBench`、`TryAdvancePreparedBill`、`TickIntervalAction`、`Patch_Fortified_WorkTableAutonomous_TickCallBase`，确认除必要注释/诊断外无残留调用。
  - [ ] 重新构建 `Assemblies/DMSNF.dll`（在 A4a 完成 1.7.9846 引用同步后），确保提交 DLL 与源码一致。

- **方案 B（备选，不建议默认采用）**：只删除注册与 Rail 调用，保留 `TickIntervalAction`/`TryAdvancePreparedBill` 作为诊断接口。风险是死代码和 `ValidateReflection` 仍会把一个不再需要的反射目标当硬要求，后续维护者容易误用。

**依赖**：M0（完成 A4a 参考集同步和测试环境）。**预估**：6–10 小时（代码 3–5 h + 实机/对照验证 3–5 h）。

**验收标准（A1）**：
1. 静态：Release 0 warning / 0 error；`dotnet test` 全部通过（不少于 145 个）；搜索确认没有活跃的手动 `TickInterval` 调用；没有 Harmony 前缀在未安装自动化时跳过 Fortified `Tick`。
2. **自动化工作台**（TableMachining 安装自动化改装）：固定镜头与缩放、同一研究员/技能/设施、同一配方与燃料；与“关闭 DMSNF 的 Fortified-only”基线比较固定 N tick 的 `curWorkAmount` 与燃料消耗：**不得高于基线**（防止 ~2 倍），燃料/工作量比例与基线一致（允许 1 个 update interval 的测量误差）；`Player.log` 无新增异常。
3. **非自动化/其他 Fortified 台**（DMS Core 的 `DMS_AutofacturerBenchBase`、Citadel 的 `FT_ArcFurnace`/`FT_HeavyChem`，以及未装自动化的 DMSNF 台）：Fortified `Tick()` 正常执行——每 250 tick 的供电输出刷新、`TryPullAndStart`、特效播放可见/可通过日志或调试观察确认；不再被前缀跳过。
4. **Rail 自动化**：河姆渡启动 bill → 引擎推进 → 段末由河姆渡 `Finish`，流程完成且产出；`prepared` 状态不再导致机械体原地空等或重复推进；读档后已有进行中的 bill 继续正常推进。
5. **回归**：DMSNF 常规禁用、启用、切换 mod 后启动；检查日志无 `HarmonyException`、`InvalidProgramException`、`MissingMethodException`、`Patch operation ... failed`。

**失败模式清单（A1 特别注意）**：
- 只删注册、忘记删 Rail 手动调用 → 仍然双倍推进；
- 只删 Rail 手动调用、忘记删 `Tick()` 前缀 → 非自动化 Fortified 台仍被跳过 `Tick()`；
- 清理 `TickIntervalAction` 但未更新 `ValidateReflection` → 诊断误报；
- 改变 `Comp_RailWorker` 判定但不处理旧存档里已存在的 Rail job → 旧任务可能空转或卡住；
- 把“自动化改装门禁”（`HasAutomationRetrofit` / `RequiresAutomationRetrofit`）误删 → 自动派单行为改变。

### 4.3 WI-02（P1）A2：重命名 DefInjected 目录并补校验

**对应条目**：A2、P1-1。**影响面**：`1.7/Languages/English/DefInjected/` 两个 XML 目录；`tools/validate_config.py`；新增/更新的验证测试；不涉及 Def 内容和程序集。

**事实依据**：反编译 `Verse.LoadedLanguage.LoadData()` 确认：遍历 `DefInjected` 的直接子目录，用目录名调用 `GenTypes.GetTypeInAnyAssembly(name)` 找 Def 类型；找不到就记录 “doesn't correspond to any def type. Skipping...” 并跳过整个目录。当前两目录对应类型全名应为：
- `DMS.NF.Retrofit.RetrofitDef`（`Source/DMSNF/Retrofit/Def/RetrofitDef.cs` 命名空间 `DMS.NF.Retrofit`）；
- `DMSNF.SpaceProject.AerospaceActivityDef`（`Source/DMSNF/SpaceProject/Platform/Defs/AerospaceActivityDef.cs` 命名空间 `DMSNF.SpaceProject`）。
- 现有 `ChineseSimplified` 只有一个 `DMSNF.ColonialOffice.MaterielCatalogEntryDef` 目录，已符合“全名”规则；英文目录需修正。

**工作项**：
- [ ] 用 `git mv` 将 `1.7/Languages/English/DefInjected/RetrofitDef/` 重命名为 `.../DMS.NF.Retrofit.RetrofitDef/`。
- [ ] 用 `git mv` 将 `1.7/Languages/English/DefInjected/DMSNF.SpaceResearch.AerospaceActivityDef/` 重命名为 `.../DMSNF.SpaceProject.AerospaceActivityDef/`。
- [ ] 两目录内的 XML 内容不改（`DMSNF_RetrofitDefs.xml` 11 个 RetrofitDef、`DMSNF_AerospaceActivities.xml` 14 个 AerospaceActivityDef 的 label/description 保持不变）。
- [ ] `tools/validate_config.py`：在 `validate_definjected` 之外增加目录类型校验：
  - 读取每个 `1.7/Languages/<lang>/DefInjected/<dir>` 的直接子目录名；
  - 标准 Def 类型允许短名（如 `ThingDef`、`JobDef`、`RecipeDef`、`ResearchProjectDef`、`ResearchTabDef`、`ScenarioDef`、`WorkGiverDef`、`ApparelLayerDef` 等，以仓库现有用法为最小集合维护）；mod 自定义类型必须精确等于 `Source/DMSNF` 中声明的 `namespace.type` 全名；
  - 解析失败即 `fail(...)`，并在错误信息中给出目录路径与期望类型示例；
  - 进一步按 `1.7/Defs/**` 的根元素/`Class` 建立 `defName → Def 类型` 映射，检查 DefInjected 标签的 DefName 属于该目录声明类型；对无法确定的继承/通用类型采用显式白名单或跳过（不得静默放过自定义类型）。
- [ ] 增加反例测试：在临时副本或测试夹具中把目录名改错，断言校验脚本失败；至少覆盖“目录名不是任何 Def 类型”与“目录名对但标签 DefName 类型不匹配”两类。
- [ ] 确认 `tools/verify-all.ps1` 已调用 `validate_config.py`（当前第 5 步），CI 的 `checks` job 也已调用；无需新增重复入口。

**依赖**：无（可与 WI-01/WI-03 并行）。**预估**：4–6 小时。

**验收标准（A2）**：
1. `python tools/validate_config.py` 通过；新的目录类型检查在当前仓库全绿（包括 11 个 retrofit + 14 个航天活动）。
2. 反例测试能稳定失败（目录改错/类型不匹配时脚本返回非零）；恢复后重新全绿。
3. 以 English 语言启动游戏：`Player.log` 中不再出现 `doesn't correspond to any def type`；游戏内 11 个 RetrofitDef 标签/描述与 14 个 AerospaceActivityDef 标签/描述均为英文。
4. 中文与其他语言加载无回归；Def 名称、存档兼容性不变（只移动语言文件目录）。

### 4.4 WI-03（P1）A3：为 `FT_transformer` 设施链接加 Citadel 条件

**对应条目**：A3、P1-2。**影响面**：`1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressIndustrial.xml`（删除 121–137 行的两个操作）；`1.7/Mods/Fortification Industrial - Citadel/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressCitadel.xml`（追加条件操作）。不涉及 C#/程序集。

**事实依据**：`FT_transformer` 由 Citadel 提供（`.../2887532326/1.6/Defs/Things/FTC_Production.xml`，`<defName>FT_transformer</defName>`；Citadel 1.7 复用 1.6 内容）；Fortress Industrial 自己对同一引用使用 `MayRequire="Aoba.Fortress.Industrial.Citadel"`。当前补丁只在 `Aoba.Fortress.Industrial` 激活时加载（`LoadFolders.xml:12`），未同时启用 Citadel 时会把不存在的 `FT_transformer` 写入原版 `TableMachining`/`FabricationBench` 的 `linkableFacilities`，产生 `Could not resolve cross-reference`。

**推荐方案**：将这两个 `PatchOperationAdd` 操作移动到已有的 Citadel 专用补丁文件 `DMSNF_Patches_RetrofitableWorkbenches.FortressCitadel.xml` 末尾（该目录由 `LoadFolders.xml:13` 在 Citadel 激活时加载），并保留 `[not(li="FT_transformer")]` 防重复；在外层或每个操作前加 `PatchOperationConditional` 检查 `Defs/ThingDef[defName="FT_transformer"]` 存在再添加，避免 Citadel 未来改名/移除时再次报错。不要改动 `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:543-555` 的运行时 `GetNamedSilentFail` 软失败逻辑。

**备选方案**：保留在 Fortress Industrial 补丁，但给两个 `<li>` 加 `MayRequire="Aoba.Fortress.Industrial.Citadel"`，或用 `PatchOperationConditional` 包住；改动更小，但仍把 Citadel 引用放在 Fortress Industrial 目录，且需确认 `MayRequire` 在补丁值节点中的语义。

**行为变化提示**：移动到 Citadel 目录后，补丁在“只启用 Citadel、未启用 Fortress Industrial”时也会加载并给原版工作台添加链接。这通常是期望行为（`FT_transformer` 存在且 DMSNF 的 VFD 逻辑可软失败），但必须在验收中覆盖该组合；若希望严格保持“只在两者同时启用时生效”，则改用备选方案或加 `PatchOperationFindMod` 条件。

**工作项**：
- [ ] 从 Fortress Industrial 补丁删除第 121–137 行操作及相关注释（若该文件末尾只剩此操作，确保 XML 结构有效）。
- [ ] 在 Citadel 补丁末尾新增等价操作，外层加存在性条件；保持 XPath 对 `TableMachining`/`FabricationBench` 的 `CompProperties_AffectedByFacilities`/`linkableFacilities` 结构匹配。
- [ ] 检查是否与 Fortress Industrial/Citadel 自身补丁产生重复（`[not(li=...)]` 保护仍保留）。
- [ ] 不修改运行时 transformer 解析逻辑。

**依赖**：无（可与 WI-01/WI-02 并行）。**预估**：2–4 小时。

**验收标准（A3）**：
1. 组合 1：启用 DMSNF + Fortress Industrial，**不启用 Citadel**：启动后 `Player.log` 无 `Could not resolve cross-reference`、无 `FT_transformer` 相关错误；原版工作台设施列表不含无效项。
2. 组合 2：DMSNF + Fortress Industrial + Citadel：机械加工台/精密装配台能正确链接 `FT_transformer`，VFD 相关功能可用；日志无错误。
3. 组合 3（行为变化核验）：DMSNF + Citadel，不启用 Fortress Industrial：无错误；若补丁按推荐方案移动，确认新增链接是否可接受并记录。
4. `python tools/validate_config.py` 通过（注意该脚本不解析全部外部 mod 交叉引用，组合测试仍不可省略）。

### 4.5 WI-04（P1）A4：同步 1.7.9846 参考集、重建 DLL 并锁定基线

**对应条目**：A4、P1-3。**影响面**：`Source/DMSNF/Libs/**`（不入库）、`Assemblies/DMSNF.dll`、`Assemblies/DMSNF.pdb`（若生成，pdb 被忽略）、`tools/sync-libs.ps1`、`tools/check-committed-dll.ps1`、可能的 `tools/rimworld-baseline.json`、`.github/workflows/ci.yml`、`.github/workflows/release.yml`、`Source/DMSNF/README_build.md`、`CHANGELOG.md`、`Source/DMSNF/Libs/README.md`。

**事实依据**：当前 Libs 中 `Assembly-CSharp` 为 `1.7.9833.26819`、`UnityStubs` 为 `1.0.0+49a0a97f`、`Waylith` 为 `1.0.0+00a28929`；本机正式版为 `1.7.9846.31964`、`UnityStubs 1.0.0+957eb954...`、`Waylith 1.0.0+f624e02c...`。审查文档已用 9846 参考集重建源码（0 warning / 0 error），重建产物 hash `55404F18F812D44F...` 与已提交 DLL `236F49B50E8878D8...` 不同。`sync-libs.ps1` 当前只检查文件存在并复制，不校验/记录游戏 build；CI 的 `build` 与 release workflow 先同步、再构建、再与已提交 DLL 比对，runner 自动更新后会出现“hash 不一致”的隐晦失败。

**策略比较**：

| 维度 | 固定基线（推荐） | 跟随本机最新 |
|---|---|---|
| 复杂度 | 低：新增一个版本清单与脚本校验 | 低 |
| 可维护性 | 高：版本变更是一次显式、可审计的提交 | 低：隐蔽漂移，难以定位 |
| 性能/发布稳定性 | 高：确定性构建与提交 DLL 可复现 | 低：每次游戏小更新都会使 hash 门禁失败 |
| 迁移成本 | 中：官方更新时需改基线、重建、更新文档（一次流程） | 低（但代价是持续不稳定） |
| 团队门槛 | 低：错误信息直接指出需要同步与重建 | 低 |

**推荐：固定基线。** 建议新增 `tools/rimworld-baseline.json`（或等价机器可读文件）作为唯一版本清单，至少记录：`Version.txt`（如 `1.7.5041 rev1065`）、`Assembly-CSharp` 的 FileVersion/ProductVersion、`UnityStubs`、`Waylith`/`Waylith.UnityCompat` 的 ProductVersion、Harmony 模组/程序集版本、以及（可选）关键 DLL 的 SHA256。`tools/sync-libs.ps1` 在复制前读取并比对；不匹配时失败并输出“本机游戏已更新，请更新基线并重建 DLL”的明确信息，同时把实际版本写入构建日志。CI 在 `sync-libs` 后打印/校验该清单；`check-committed-dll.ps1` 继续负责 DLL hash 比对。官方 1.7 小版本更新时按固定流程更新该文件、`README_build.md`、`CHANGELOG.md` 并重建提交 DLL。

**工作项**：
- [ ] **A4a（M0 先做）**：在本机 1.7.5041/9846 上执行 `tools/sync-libs.ps1`，确认 4 个游戏程序集 + Harmony 同步到 `Source/DMSNF/Libs/`，Fortified 只写入被忽略的 `Fortified.local.props`（外部引用），不复制进仓库。
- [ ] 新增/更新基线清单与 `sync-libs.ps1` 校验逻辑；验证不匹配时会失败、匹配时通过；检查 `Fortified` 外部引用路径逻辑不变。
- [ ] 更新 `.github/workflows/ci.yml` 与 `release.yml`：在 `Sync` 步骤后显示/校验基线；保持“同步→构建→比较已提交 DLL”的顺序与既有权限/自托管 runner 约束。
- [ ] **A4b（代码冻结后）**：用 9846 参考集执行 `tools/rebuild-dll.ps1`，重建 `Assemblies/DMSNF.dll`；运行 `tools/check-committed-dll.ps1`、`tools/verify-deterministic.ps1`，记录新 DLL 的 SHA256。
- [ ] 更新 `Source/DMSNF/README_build.md`（第 19–22、39–44 行附近）中的 Assembly-CSharp/UnityStubs/Waylith 版本；更新 `CHANGELOG.md:11` 记录；更新 `Source/DMSNF/Libs/README.md` 的日期/版本说明；全仓搜索 `1.7.9833`、`49a0a97f`、`00a28929` 的当前性引用，逐条确认。
- [ ] 如本次最终选定公开仓库交付，则同时核对公开仓库已有的 `tools/package-release.ps1`、7 步 `verify-all.ps1` 等工具是否需要在本地补回（见第 7 节与 Q3），避免最终合入时丢失。
- [ ] 不要把 `Libs/**/*.dll` 或 `Fortified.dll` 纳入 Git；保留发布包“不含 Fortified”的校验。

**依赖**：A4a 是 WI-01 C# 构建的前提，放 M0；A4b 必须等 WI-01/WI-02/WI-03 代码与 XML 冻结后执行；B2 的文档改动与 A4 的文档改动协调避免冲突（不同文件为主）。**预估**：5–8 小时（A4a 1–2 h + 脚本/CI/文档 2–3 h + 最终重建/校验 2–3 h）。

**验收标准（A4）**：
1. `tools/sync-libs.ps1` 在正确基线（1.7.5041/9846）下通过并复制 5 个引用；人为改错基线版本（或不匹配）时失败且信息明确。
2. `dotnet build Source/DMSNF/DMSNF.csproj -c Release` 0 warning / 0 error；`dotnet test` 全通过（≥145）；`python tools/validate_config.py` 全通过。
3. `tools/rebuild-dll.ps1` 后 `Assemblies/DMSNF.dll` 与源码 Release 构建 hash 一致；`check-committed-dll.ps1` 输出一致；`verify-deterministic.ps1` 两次构建 hash 相同。
4. `README_build.md`、`CHANGELOG.md`、`Libs/README.md` 中当前版本号与 `Libs` 实际内容一致；CI 日志显示基线版本。
5. 新 DLL 在 1.7.5041 实机 smoke 中加载（见第 6 节），日志无版本不兼容/绑定异常。

### 4.6 WI-05（P2）B1：更新 DMS Core 1.7 工坊链接

**对应条目**：B1、P2-1。**影响面**：`About/About.xml:29`、`README.md:31`。

**事实依据**：旧条目 `3121742525` 在本机创意工坊目录为空；当前安装的 1.7 版 `Aoba.DeadManSwitch.Core`（`supportedVersions: 1.7`，modVersion 2.0.5）位于 `3819799478`。DMSNF 的 `packageId=Aoba.DeadManSwitch.Core` 依赖保持不变。

**工作项**：
- [ ] 将 `About/About.xml` 的 `steamWorkshopUrl` 与 `README.md` 安装依赖链接从 `3121742525` 改为 `3819799478`（或你指定的统一发布页；改前确认该页面为当前 1.7 条目）。
- [ ] 检查 `About.xml` 的 `packageId` 与 `displayName` 不变，避免影响依赖解析。
- [ ] 如 README 其他位置仍有旧链接，一并替换。

**依赖**：无。**预估**：0.5 小时。

**验收标准**：两处链接一致且指向当前 1.7 工坊条目；`validate_config.py` 通过；不影响加载/依赖解析。

### 4.7 WI-06（P2）B2：清理当前性注释与过时“捆绑 Fortified”描述

**对应条目**：B2、P2-2。**影响面**：源码注释、语言 XML 注释、`Retrofit_Compatibility_Whitelist.txt`、历史评估报告。

**工作项**：
- [ ] `Source/DMSNF/ColonialOffice/Def/MaterielAllowanceTuningDef.cs:6`、`NewsEntryDef.cs:28`、`Shell/ColonialOfficeMarqueeText.cs:27`、`Source/DMSNF/MaterielAllowanceTuning.cs:8`：`1.6/...` 改为 `1.7/...`。
- [ ] `1.7/Languages/English/DefInjected/ScenarioDef/DMSNF_Scenarios.xml:3`：同步路径改为 `1.7/...`。
- [ ] `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs:217` 的“当前捆绑的 Libs/Fortified/Fortified.dll”改为“外部 Fortified 1.7 当前满足该不变量，升级 Fortified 后需回归验证”；若 WI-01 删除了该注释所在类，则在 B2 检查清单中记录“已随 A1 移除”，并确保其他位置不再声称捆绑。
- [ ] `Retrofit_Compatibility_Whitelist.txt` 中所有 `1.6/...` 的 `参考来源`/`source` 行（当前 14 行：21、67、108、124、145、156、210、270、316、357、373、394、405、459）改为 `1.7/...`；确认 `1.7/...` 对应路径存在。
- [ ] `Source/DMSNF/Docs/RIMWORLD_1.7_MIGRATION_ASSESSMENT.md` 开头（第 3 行附近）增加“历史快照，已被 `README_build.md`/`CHANGELOG.md` 的现行状态取代”的链接/说明；正文保留历史属性，不重写。
- [ ] 全仓搜索当前性 `1.6/` 引用；区分“历史说明/迁移记录”与“现行操作指引”，只改后者；记录保留项。

**依赖**：WI-01（避免注释冲突）。**预估**：1–2 小时。

**验收标准**：现行注释/白名单路径均指向存在的 `1.7/...`；无“当前捆绑 Fortified”的过时表述；历史评估报告有替代指针；`git diff` 仅注释/文档变更，不影响构建。

### 4.8 WI-07（P2-3）P2-3：建立可复跑的校验与 smoke 清单

**对应条目**：P2-3（改进建议）。**影响面**：`tools/validate_config.py`、`tools/verify-all.ps1`（检查入口）、可选 `tools/check-player-log.ps1`、`Source/DMSNF/README_build.md` 或新增 `Source/DMSNF/Docs/Release_Smoke_Checklist.md`。

**工作项**：
- [ ] A2 的 DefInjected 目录/类型校验已并入 `validate_config.py`，并确保 `verify-all.ps1` 与 CI `checks` job 都执行它。
- [ ] 在发布说明或构建文档中增加“发布前 smoke checklist”：固定 mod 组合、新日志确认、日志禁用关键词、各模块功能路径、A1 固定镜头测量方法、A3 组合矩阵。
- [ ] （建议）新增 `tools/check-player-log.ps1`：读取最新 `Player.log`，检查日志时间晚于本次启动、包含 DMSNF 已加载信息，并搜索禁用模式：`incompatible version`、`HarmonyException`、`InvalidProgramException`、`Patch operation ... failed`、`doesn't correspond to any def type`、`Could not resolve cross-reference`、`MissingMethodException`、`TypeLoadException`。返回非零表示失败，并打印匹配行与路径；不修改日志。
- [ ] 保留 `git ls-files` 守卫（`Libs/**/*.dll`、`Fortified.dll` 不得入库）；同步引用后仍检查。
- [ ] 可选：把 `tools/verify-deterministic.ps1` 纳入本地一条龙（若最终与公开仓库的 7 步 `verify-all.ps1` 对齐，见 Q3）。

**依赖**：WI-02（校验函数）；无其他硬依赖。**预估**：3–5 小时。

**验收标准**：新校验在 CI/本地均可重复执行；反例测试能失败；smoke checklist 可直接按项勾选；日志扫描工具在干净的本次日志上通过、对含禁用词的测试日志能失败；发布包/仓库守卫仍有效。

---

## 5. 实施阶段、依赖与工作量

### 5.1 阶段/里程碑

| 里程碑 | 内容 | 包含工作项 | 依赖 | 出口标准 | 预估 |
|---|---|---|---|---|---|
| **M0 基线冻结与环境准备** | 确认开放问题；冻结代码与版本；同步 1.7.9846 引用（A4a）；跑基线门禁；部署隔离测试副本 | WI-04（A4a）、WI-08 准备 | Q1/Q2/Q3 决策 | 基线报告（HEAD、DLL hash、版本清单、门禁结果）；`adapt/rimworld-1.7` 从商定基线创建；测试副本指向当前构建 | 2–4 h |
| **M1 P0 正确性修复** | A1 全部代码/清理/注释 + 构建 + 关键实机验证 | WI-01 | M0 | A1 验收 1–5 通过；DLL 重建并提交（或纳入下个提交） | 6–10 h |
| **M2 P1 加载/补丁修复** | A2 目录重命名 + 校验 + 反例测试；A3 补丁条件修复 | WI-02、WI-03（可并行） | M0 | A2、A3 各自验收通过（A2 的英文实机检查可在 M5 汇总，但本地需先自测） | 6–10 h |
| **M3 正式版基线收口** | A4b 最终重建、版本文档、CI 基线校验、DLL 一致性 | WI-04（A4b） | M1（C# 冻结）；M2（校验已合入） | A4 验收 1–5 通过；`Assemblies/DMSNF.dll` 与 9846 Release 构建一致 | 5–8 h |
| **M4 文档与可复跑质量门** | B1、B2、P2-3 | WI-05、WI-06、WI-07 | M0；WI-06 ← WI-01；WI-07 ← WI-02 | 文档/链接更新；smoke checklist 与日志扫描可用；静态校验全绿 | 4.5–7.5 h |
| **M5 完整实机 smoke 与回归** | 第 6 节场景 S1–S7；修复发现的问题并回归 | WI-08 | M1–M4 | 所有可执行场景通过；记录日志/截图/测量数据；不可执行场景（CE/VFE/VEF）明确标记 | 4–8 h |
| **M6 合并与仓库收口** | 合并到 `main`；最终门禁；按批准方案清理本地分支/worktree；交付公开仓库（若确认） | 第 7 节 | M5 + 你的明确批准 | 本地/交付仓库只剩 `main`；`main` 上最终门禁与 smoke 通过；无未跟踪的临时内容 | 1–3 h |

**总预估**：28.5–50.5 人时（约 3.6–6.3 人日）；含 20% 缓冲约 4.3–7.6 人日。不含外部 1.7 可选 mod 的等待时间。

### 5.2 依赖关系（文字版）

- M0 → M1、M2、M4（WI-05/06/07 的基础环境）；A4a 的同步是 M1 构建与 M3 最终重建的前置。
- M1（A1）→ M3 的最终 DLL 重建；M1 → M4 的 B2 注释清理。
- M2（A2 校验）→ M4 的 P2-3；M2 的 XML 修改不改变 DLL，但应在 M3 前完成，避免最终重建后又要改动。
- M3 的最终 DLL 重建必须在 M1 之后、M5 之前；如果 M2/M4 不改 C#，不阻塞重建，但为减少重建次数，建议等所有 C#/配置改动完成后再做 A4b。
- M5 必须在 M1–M4 全部完成且 DLL 已重建后进行；M6 必须在 M5 通过并拿到你对分支/远端清理的明确批准后进行。

### 5.3 建议提交切分（便于逐项回滚）

| 提交/PR 主题 | 内容 | 说明 |
|---|---|---|
| `chore(build): align RimWorld 1.7.9846 reference baseline` | WI-04a + baseline 校验 + 必要文档版本 | 先让所有后续 C# 提交在一致基线上构建 |
| `fix(retrofit): stop manual Fortified TickInterval advancement` | WI-01 + 重建 DLL | 单一主题；含 A1 验收记录 |
| `fix(l10n): make DefInjected directories match Def type names` | WI-02 + 校验/反例测试 | 单一主题 |
| `fix(patches): gate FT_transformer link on Citadel` | WI-03 | 单一主题 |
| `chore(build): finalize 1.7.9846 DLL and release baseline` | WI-04b 最终重建/文档 | 依赖 WI-01 完成 |
| `docs: update 1.7 links and stale references` | WI-05 + WI-06 | 可拆成两个提交 |
| `chore(tools): add DefInjected validation and smoke checklist` | WI-07 | 可并入 WI-02 的校验提交或独立 |

> 若严格遵循仓库“一个 PR 只做一个主题”，可按上表拆为多个短分支/PR；若单人开发追求低开销，可采用单一适配集成分支 + 上述原子提交（见第 7 节对比）。

---

## 6. 验证与验收

### 6.1 静态/构建门禁

| 检查 | 命令（仓库根目录） | 通过标准 | 何时跑 |
|---|---|---|---|
| Release 构建 | `dotnet build Source/DMSNF/DMSNF.csproj -c Release` | 0 warning / 0 error（`TreatWarningsAsErrors=true`） | 每次 C# 改动 |
| 单测 | `dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj -c Debug`（或 Release） | 全部通过；总数不少于基线 145；新增测试通过 | 每次改动 |
| XML/Def/本地化校验 | `python tools/validate_config.py` | 所有检查通过；A2 新目录类型校验通过 | 每次 XML/校验改动 |
| 重建与一致性 | `tools/rebuild-dll.ps1`；`tools/check-committed-dll.ps1` | 已提交 `Assemblies/DMSNF.dll` 与 Release 构建 hash 一致 | 每次 C# 改动/合并前 |
| 确定性 | `tools/verify-deterministic.ps1` | 两次 Release 构建 hash 相同 | 最终合并前 |
| 一条龙门禁 | `tools/verify-all.ps1`（注意会覆盖 DLL，需关闭游戏） | 全部步骤通过 | M3/M5/M6 |
| 代码格式 | `dotnet format Source/DMSNF.Tests/DMSNF.Tests.csproj --verify-no-changes` | 通过（如环境支持） | 合并前 |
| 差异卫生 | `git diff --check`；`git ls-files` 检查 DLL | 无空白错误；无 `Libs/**/*.dll`/`Fortified.dll` | 合并前 |
| CI | `checks` 与自托管 `build` 两个 job | 通过；日志显示 1.7.9846 基线与新 DLL hash | 推送/PR |

> 审查文档已记录当前基线：Release 0/0、145 test passed、validate_config 全通过、当前 Libs 下已提交 DLL 一致。**本次规划只复核了版本与反编译事实，未重跑构建/测试**；M0 的第一步是在最终选定基线上重跑并记录这些门禁结果。

### 6.2 实机 smoke 矩阵

> 所有实机测试必须使用**从当前源码/当前 DLL 重建并部署的隔离副本**，且 `Player.log` 必须是本次新生成的日志；不得使用现有的旧副本或 2026-12-16 19:11 的旧日志。建议先备份原游戏 Mods 目录下的 DMSNF 副本，使用单独的测试 mod 目录或 junction；测试结束恢复。

| 场景 | 启用组合 | 验证内容 | 通过标准 |
|---|---|---|---|
| S1 基础加载 | Harmony、Biotech、Odyssey、DMS Core 1.7、Fortified 1.7、DMSNF（当前构建） | 启动到主菜单并加载可丢弃存档；检查 mod 列表/日志 | 无 `incompatible version`；DMSNF 出现在加载列表；无 `HarmonyException`、`InvalidProgramException`、`MissingMethodException`、`TypeLoadException`、`Patch operation ... failed`；`Player.log` 时间晚于启动 |
| S2 英文加载与标签 | 同 S1，游戏语言 English | 两个修正目录；11 个 RetrofitDef、14 个 AerospaceActivityDef | 日志无 `doesn't correspond to any def type`；游戏内这些 label/description 为英文 |
| S3 A1 工作台行为 | S1 +（可选）Citadel；TableMachining 装自动化改装 | 固定镜头/缩放；同一配方、研究员、设施；对比 Fortified-only 基线（关闭 DMSNF）与 DMSNF 的固定 N tick `curWorkAmount`、燃料；观察供电/特效/拉料 | 工作量推进不高于基线（无 2 倍）；燃料/工作量比例一致（允许测量误差）；DMS Core/Citadel 的 Fortified 台 `Tick()` 正常执行；Rail 启停/收尾正常；日志无新增异常 |
| S4 A3 条件组合 | (a) DMSNF + Fortress Industrial，无 Citadel；(b) 三者全开；(c) 可选 Citadel-only | 检查日志与工作台设施链接 | (a) 无 `Could not resolve cross-reference ... FT_transformer`；(b) 链接可用；(c) 若按推荐方案实现，记录新增链接行为且无错误 |
| S5 功能与 UI 回归 | S1 + Citadel/Cinders/DMSE（已安装者） | ColonialOffice 对话框；SpaceProject 发射台、试车台窗口、ghost、UI 图标、贴图、粒子/特效；保存/读档 | 无缺失贴图/空引用/布局异常；关键操作可用；读取旧存档与保存后重启无错误 |
| S6 可选兼容（阻塞项） | CE 1.7、VFE Power/Production 1.7、VEF Core 1.7（若可用） | 对应补丁目标、配方、雇佣对话/反射路径 | 若版本不可用：标记“未验证/不承诺”，不伪造结论；若可用：按审查文档 §2.3 逐项验证 |
| S7 旧 DLL 绑定（诊断，非门禁） | 1.7.9846 上加载 1.7.9833 编译的旧已提交 DLL | 记录是否因 `LaxAssemblyBinding` 可加载、是否有反射失败 | 仅作对照记录；交付以 9846 重建的新 DLL 为准，不把旧 DLL 可加载当验收 |
| S8 外部联动 | DMS Core、Fortified、Citadel、Cinders、DMSE 按可用版本组合 | 生产台、熔炉、发电机、配方、A1/A3 重点路径 | 无新错误；关键工作台/设施行为与各自模组预期一致 |

**日志检查关键词**（S1–S8 通用）：`incompatible version`、`HarmonyException`、`InvalidProgramException`、`Patch operation ... failed`、`doesn't correspond to any def type`、`Could not resolve cross-reference`、`MissingMethodException`、`TypeLoadException`。同时确认日志中包含本次启动时间与 DMSNF 加载记录。

### 6.3 A1 固定镜头测量协议（建议）

1. 用两个干净的可丢弃存档：基线组只启用硬依赖 + Fortified（不启用 DMSNF）；实验组启用 DMSNF。两组使用同地图、同工作台位置/连接设施、同研究员（技能/状态）、同配方/材料/燃料。
2. 固定镜头位置与缩放（避免 `GetCameraUpdateRate` 改变 update rate 间隔）；游戏速度保持同一档；记录起始 tick、`curWorkAmount`、燃料数。
3. 运行固定 N tick（建议 600 tick 与一个完整段各一次），记录结束 tick、`curWorkAmount`、燃料、供电输出变化、是否触发 `TryPullAndStart`/特效。
4. 判据：实验组工作量降幅不得高于基线（不得出现约 2 倍推进），燃料/工作量比例与基线一致（允许一个 update interval 的测量误差）；非自动化/其他 Fortified 台不再出现“Tick 被跳过”的供电/特效缺失。记录原始数据与截图，作为 A1 验收附件。

### 6.4 每条审查条目的验收映射

| 条目 | 完成后的验收（摘要） | 回归检查点 |
|---|---|---|
| A1/P0-1 | 见 WI-01 验收 1–5；实机 S3 通过 | 每次改动后 Release/单测/日志；A1 修复后复测 DMS Core、Citadel、Rail、读档 |
| A2/P1-1 | 见 WI-02 验收 1–4；实机 S2 通过 | validate_config（含反例）；English/Chinese 启动；DefName 与存档兼容 |
| A3/P1-2 | 见 WI-03 验收 1–4；实机 S4 覆盖三组合 | 组合启动日志；工作台设施链接；不改变运行时 transformer 逻辑 |
| A4/P1-3 | 见 WI-04 验收 1–5；实机 S1 通过 | 每次官方更新按基线流程；CI 日志显示版本；DLL hash/确定性；Libs 不入库 |
| B1/P2-1 | 链接指向 3819799478，依赖可解析 | 启动加载；About/README 一致 |
| B2/P2-2 | 现行路径/注释/白名单修正，历史报告有指针 | 全仓搜索当前性 `1.6/`；`git diff` 仅文档 |
| B3 | Release 0 warning，无 CS0618/移除 API 引用 | 每次 Release 构建 |
| P2-3 | 校验/日志扫描/清单可复跑 | 反例测试；发布前 checklist 逐项勾选 |
| 审查 §2.3 | 可执行项全部实机通过；不可执行项明确标记 | M5/M6 最终回归 |

---

## 7. 分支方案

### 7.1 当前 Git 拓扑（2026-12-18 复核）

| 对象 | 当前状态 |
|---|---|
| 本地分支 | `main` @ `a6c97fc`（在 `D:/ModDev/NewFrontier-main` 检出）；`feat/space-project-research` @ `9fca0f2`（当前工作树，领先其 upstream 1）；`feat/colonial-office-ui-rework`（已并入 `main`）；`legacy/1.6`（已并入 `main`） |
| Worktree | `D:/ModDev/NewFrontier-dev`（当前，feat 分支，含未跟踪的审查文档、规划文档及 `Docs/Copy/`、`tools/copy_doc.py`、`tools/copy_preview.py`）；`D:/ModDev/NewFrontier-main`（`main`，干净）；`D:/ModDev/NewFrontier-rel`（detached `a6c97fc`，干净） |
| 远端 | `origin` = `https://github.com/lCNiMiNCL/The-Deadman-s-Switch-New-Frontier-archive.git`（归档、Private、已 archived；有 4 条分支：main、feat/space-project-research、feat/colonial-office-ui-rework、legacy/1.6） |
| 新公开仓库 | `lCNiMiNCL/Dead-Man-Switch-NewFrontier`（Public、未归档、只有 `main`；tip `e61c590`，DLL 590,848 B；有 `tools/package-release.ps1` 等本地没有的工具；其 `main` 不在本仓库对象库中，历史与本地不同源待 fetch 确认） |
| 标签 | 本地有 `v0.4.0`；本次分支清理默认不动标签（需你确认是否保留/迁移） |

> 重要：`main` 当前在另一个 worktree 检出，不能在 `D:/ModDev/NewFrontier-dev` 直接切换/删除 `main`；清理前必须先处理 worktree。另，`Repository_Workflow.md` §2.3 要求删除分支/worktree/远端引用前先确认没有独有提交与未跟踪资料，并明确确认；本规划遵守该规则。

### 7.2 开发分支组织对比

| 维度 | 方案 A：单适配集成分支（推荐） | 方案 B：逐项短分支 + 逐项 PR | 方案 C：直接在 main 开发 |
|---|---|---|---|
| 复杂度 | **低–中**：一条 `adapt/rimworld-1.7`，原子提交按条目拆分 | 中：5–7 条短分支，需要逐条创建/合并/删除 | 低（但流程违规） |
| 可维护性 | 高：提交按条目可单独 revert；审查集中在一条历史 | 高：逐项可审查/回滚；但分支较多，需及时清理 | 低：难以审查回滚，违反仓库流程 |
| 性能/交付稳定性 | **高**：一次完整的集成验证后合并 | 中–高：每项独立验证，但多次合并增加冲突/重复构建 | 中：直接改主干风险最高 |
| 迁移成本 | 低：一次合并、一次清理 | 中：多次 PR/合并/CI | 低，但清理/回滚成本高 |
| 团队门槛 | 低：适合单人 + AI | 中：适合有外部审查者 | 低但纪律要求高 |

**推荐：方案 A**（`adapt/rimworld-1.7` 从商定的 `main` 基线创建；按第 5.3 节原子提交；一次最终合并）。若你要求严格遵循“一 PR 一主题”，改用方案 B：按 5.3 节拆为短分支，每个合并后立即删除，最终仍然只保留 `main`。**明确不推荐方案 C**。

### 7.3 推荐执行流程（待审批后执行，以下均未执行）

**阶段 0：基线并入（需 Q2/Q3 确认）**
1. 先确认“当前 `feat/space-project-research` 的内容是否并入 `main`”。
2. 若确认：在 `D:/ModDev/NewFrontier-main` 干净 worktree 中 `git fetch` 后，将 `feat/space-project-research` 并入 `main`（若可 fast-forward 则 ff；否则显式 merge，不使用 rebase/force-push）；记录合并后的 `main` SHA。合并后 `main` 应包含 `9fca0f2` 及其全部内容。
3. 在 `D:/ModDev/NewFrontier-dev`（或指定工作树）创建 `adapt/rimworld-1.7`（从新的 `main` 起）；M0–M5 在该分支按 5.3 节提交。

**阶段 1：合并前的最终验证**
4. 在适配分支完成 M1–M5；合并前运行完整门禁（6.1）与 smoke（6.2）；记录结果与证据。
5. 若 `main` 在开发期间有新提交，在适配分支显式 merge `main` 解决冲突（不强推、不 rebase 已推送分支）；解决后重跑完整门禁与受影响场景。

**阶段 2：合并与收口（需再次确认删除操作）**
6. 将 `adapt/rimworld-1.7` 并入 `main`（可 ff 则 ff，否则 merge commit）；在 `main` 上再跑完整门禁与最终 smoke；确认 `main` 包含所有工作项。
7. **合并后、删除前**：记录所有待删分支的 SHA；运行 `git branch --merged main` 与 `git log main..<branch>` 确认无独有提交；确认 worktree 干净、无未跟踪且未备份的文件。可在仓库外创建 `git bundle` 备份（不新增分支）。
8. **清理本地分支**：按 `Repository_Workflow.md`，用 `git branch -d`（不用 `-D`）删除已合并分支：`adapt/rimworld-1.7`、`feat/space-project-research`、`feat/colonial-office-ui-rework`、`legacy/1.6`。若 `-d` 拒绝，先调查独有提交，不绕过安全检查。
9. **清理 worktree**：先处理 `D:/ModDev/NewFrontier-main` 与 `D:/ModDev/NewFrontier-rel`（均干净）；经确认后用 `git worktree remove <path>` 移除；不要在 dev 仍检出 feat 时删除 `main`。之后在 `D:/ModDev/NewFrontier-dev` 切换到 `main`（`git switch main`），确保当前工作树是唯一 worktree（或按你指定的保留方案）。`D:/ModDev/NewFrontier-dev` 中未跟踪的文档/工具按 Q7 决定保留、移动或提交，处理完再删除分支，避免误删资料。
10. **最终核对**：`git branch -a`、`git worktree list`、`git status`、`git log --oneline --decorate -5` 只显示 `main`（以及远端 `main`）；`git branch --merged main` 不再有遗留分支。
11. **远端交付（见 7.4）**：按 Q3 决定是否切换到新公开仓库；只推送 `main`；核对远端分支只有 `main`；归档仓库保持原样（不向其推送/删除分支）。

### 7.4 交付远端与历史处理

现状：`origin` 是归档仓库（有 4 条分支）；新公开仓库只有 `main`，tip `e61c590`，与本地 `main` 不是同一提交，且包含本地没有的 `tools/package-release.ps1` 等文件。必须避免“清理后丢失公开仓库已有工具”或“误向归档仓库推送”。

**推荐方案：以新公开仓库为交付目标，保留其干净历史**
- 先 fetch 公开仓库的 `main`，确认与本地 `main` 的共同祖先/差异；在临时 worktree 中把本地最终 `main` 的已验证内容与公开 `main` 已有的非代码工具（`package-release.ps1`、7 步 `verify-all.ps1`、其 README/CI 更新等）合并对齐，解决差异后形成一次快照提交（或少量按主题提交）置于公开 `main` 之上。
- 推送 `main`，验证公开仓库分支只有 `main`。**不向归档仓库做删除/推送操作**；它继续作为归档。
- 若你要保留旧归档历史之外的内容，必须显式决定；若公开仓库的旧 `main` 与本地内容差异导致快照改动巨大，先确认“最终要公开的内容是否就是当前适配后的完整树”（Q2）。

**备选：合并无共同祖先的历史**（不推荐）：可能把旧历史/旧文件带回，审查与清理成本高；**直接 force-push 本地 main**（不推荐，除非你明确要求重写公开仓库历史并接受协作者影响）。无论哪种，都在你确认后进行；本规划阶段不执行任何远端写操作。

### 7.5 清理时机

- **只在**：所有代码/文档改动完成 → 全部门禁与 smoke 通过 → 合并到 `main` → 再跑一次 `main` 门禁 → 收到你对分支/worktree/远端清理的明确批准之后。
- 之前不动 `feat/*`、`legacy/1.6`、`main`、worktree 与远端引用；也不运行 `git remote prune`/`git worktree prune`/自动清理。
- 删除前备份（bundle 或 SHA 列表）放在仓库外；确保不把第三方 DLL 带入归档/公开包。

---

## 8. 风险、边界与失败模式

| 编号 | 风险/阻塞 | 触发条件 | 影响 | 应对/缓解 |
|---|---|---|---|---|
| R-1 | 版本口径不一致 | 有人仍以 1.7.9833 或公开仓库旧基线为准 | 构建/DLL hash/验收结论不一致 | 开工前确认 Q1；基线清单 + `sync-libs` 校验；所有门禁记录版本 |
| R-2 | 本地/dev/公开/归档多套历史与内容分叉 | 合并或清理时直接推送/覆盖 | 丢失公开仓库工具（package-release 等）或误改归档仓库 | Q3 先决；fetch 后比对；快照提交保留公开历史；归档不动；必要时把公开工具先移植回来 |
| R-3 | A1 实机测量误差或误判 | 相机 update rate/游戏速度/设施状态不一致 | 错误地认为“已修复”或“仍有双倍” | 固定镜头/缩放/研究员工况；对照 Fortified-only；记录数据；用 `Player.log`/截图辅助 |
| R-4 | Harmony 3 / `PatchAll` 运行时语义未验证 | 动态补丁目标变化、异常吞噬/失败传播 | 运行期补丁未生效或启动报错 | 审查文档已静态核对目标；M5 实机检查日志与行为；失败项逐条定位；不在本次引入大范围重写 |
| R-5 | 外部 Fortified 升级改变内部行为 | 上游更新 `Tick`/`TickInterval`/字段/参数名 | A1 修复或 Retrofit 补丁失效 | WI-01 依赖引擎调度而非私有手动推进；保留 `ValidateReflection` 诊断；在 README/注释记录不变量；升级后回归 |
| R-6 | 可选 mod 1.7 不可用（CE/VFE/VEF） | 本机仅有 CE 1.6、未装 VFE/VEF | 无法完成对应兼容验收 | 核心验收不阻塞；明确标记“未验证/不承诺”；若用户能提供 1.7 版本再补测；不要在发布说明中声称已验证 |
| R-7 | 1.7 正式版继续小版本更新 | 开发期间 Steam 自动更新 | 参考集漂移、DLL hash 失败、实机版本改变 | 固定基线；M0 冻结版本；如中途更新，重跑 sync/rebuild/门禁与 smoke；记录实际版本 |
| R-8 | 分支/worktree 清理造成资料丢失 | 未提交的审查/规划文档、Copy 工具、未推送提交 | 数据丢失、误删 | 清理前 `status`/备份；先处理未跟踪文件；`git branch -d`；worktree remove；用户确认；不 prune |
| R-9 | A2 校验误报或漏报 | Def 类型继承/Class/标准类型命名不统一 | 校验阻断正常构建或继续漏检 | 以仓库现有用法 + 显式标准类型集合实现；反例测试；不确定项显式白名单并记录；游戏加载规则以反编译为准 |
| R-10 | `Assemblies/DMSNF.dll` 二进制冲突/不可复现 | 合并冲突或 SDK/路径差异 | 提交 DLL 与源码不一致、CI 失败 | 禁止手工选择 ours/theirs；冲突后按源码重建；`PathMap`/`Deterministic` 已配置；`verify-deterministic.ps1`；提交前 `check-committed-dll` |
| R-11 | UI/渲染问题未暴露 | 仅编译/单测通过 | 贴图、IMGUI 布局、特效异常 | M5 实机 S5；特别检查 ColonialOffice、SpaceProject 窗口、发射台/试车台、ghost/粒子；记录截图 |
| R-12 | 范围蔓延或基线夹带未评审功能 | 当前分支含 SpaceProject 等未入 main 工作 | 交付内容超出“1.7 适配”承诺 | Q2 明确内容基线；按 5.3 提交切分；不在本次新增功能；合并前确认 diff 仅包含计划项 |

**A1 边界条件补充**：非自动化 Fortified 台在修复后由引擎推进；如果某些台 `tickerType` 不是 `Normal` 或不在 `AutomatableBenches`，必须确认其 `TickInterval` 仍被引擎调用（审查文档已确认 DMS Core/Citadel 的台为 `tickerType=Normal`）。`Fortified.Building_WorkTableAutonomous` 的 `prepared`/`CanRun` 判断在 `TickInterval` 内；修复不应改变这些条件。旧存档中正在进行的 Rail job/工作台状态需专门读档验证。

---

## 9. 待确认的开放问题（请逐项选择/回复）

| 编号 | 问题 | 选项 | 建议 | 不确认的影响 |
|---|---|---|---|---|
| **Q1** | “1.7 正式版”的构建基线锁定为哪个版本？ | A. 本机 `1.7.5041 rev1065 / Assembly-CSharp 1.7.9846.31964`；B. 锁定仓库现有 `1.7.9833.26819`；C. 其他 | **A**；后续官方 1.7 小更新按固定流程同步并重建 | 基线不定，A4、DLL hash 与 smoke 结论无法一致 |
| **Q2** | 本次适配的内容基线是否采用当前 `feat/space-project-research` @ `9fca0f2`（含 SpaceProject 等尚未入 main 的内容）并并入 `main`？ | A. 是（推荐，审查文档即基于此）；B. 否，只适配某些 main 内容；C. 其他 | **A** | 决定最终 diff、是否需要合并无主功能、是否需要重建公开仓库内容 |
| **Q3** | 最终交付到哪个远端？当前 `origin` 是归档仓库，新公开仓库只有 main 且历史/工具不同 | A. 新公开仓库（保留其历史，快照/对齐提交，归档不动）；B. 当前归档仓库（不建议）；C. 其他 | **A**；先 fetch 对齐公开 main 的 `package-release.ps1` 等工具，再决定快照提交 | 清理/推送可能误改归档或丢失公开仓库既有内容 |
| **Q4** | CE/VFE Power/Production/VEF Core 的 1.7 验证边界？ | A. 核心验收不阻塞，标记未验证/不承诺（推荐）；B. 必须补齐 1.7 版本并验证后才交付；C. 只验证其中部分 | **A**（若你能提供 1.7 版本，执行期再补 B） | 是否阻塞发布、发布说明如何写 |
| **Q5** | A1 采用哪种清理范围？ | A. 全量删除手动推进与相关死代码（推荐）；B. 只删注册/调用，保留 delegate 供诊断 | **A** | 影响 diff 大小与后续维护 |
| **Q6** | A3 采用哪种修复位置？ | A. 移入 Citadel 补丁目录并加存在性条件（推荐）；B. 留在 Fortress Industrial 补丁加 `MayRequire`/条件 | **A**；并接受“Citadel-only 也生效”的行为变化 | 影响补丁激活矩阵与文件位置 |
| **Q7** | 分支/worktree 清理范围与授权：本地只留 `main`；删除 `feat/*`、`legacy/1.6`、`adapt/rimworld-1.7`；移除 `D:/ModDev/NewFrontier-main` 与 `NewFrontier-rel` 两个干净 worktree，最终以 `NewFrontier-dev` 作为 `main` 工作树；归档仓库不改；标签 `v0.4.0` 保留 | A. 全部按此执行（需你对删除明确确认）；B. 保留部分 worktree/分支；C. 其他 | **A**；先备份 SHA/bundle，再执行 | 不确认则无法满足“只保留一条 main”；误删风险 |
| **Q8** | 未跟踪文件如何处理：审查文档、规划文档（根目录）；`Source/DMSNF/Docs/Copy/`；`tools/copy_doc.py`、`tools/copy_preview.py` | A. 将两份文档纳入仓库（建议放 `Source/DMSNF/Docs/` 或按你指定位置），个人 Copy 工具移出仓库/忽略；B. 全部保留在工作区不入库；C. 全部删除/其他 | **A**（至少保留审查与规划文档作可追溯依据；Copy 工具非构建输入） | 清理 worktree/合并时可能丢失；影响最终仓库内容 |
| **Q9** | 是否调整 `modVersion`（当前 `0.4.0`）？ | A. 不调整，除非单独发版；B. 调为 `0.4.1`（适配修复补丁版）；C. 调为 `0.5.0` | **A**（若本次要发版则 B） | 影响 About/CHANGELOG/发布标签 |
| **Q10** | 执行期是否允许我启动游戏、部署隔离测试副本（备份现有 Mods 副本、可丢弃存档）并本地操作 `D:/ModDev` 下的 worktree？还是由你手动跑实机验收？ | A. 允许按上述隔离方式执行（推荐，效率高）；B. 我准备构建/清单，你手动跑游戏并回传日志/截图；C. 其他 | **A**（需你明确授权；不覆盖正常存档） | 影响 M5 实机验收是否可按时完成 |
| **Q11** | 公开仓库的 `package-release.ps1`、7 步 `verify-all.ps1` 等本地缺失工具是否要补回最终 `main`？ | A. 补回并与本地改动对齐（推荐，若交付公开仓库）；B. 以本地工具集为准（删除/不包含）；C. 其他 | **A**（与 Q3 A 配套） | 交付公开仓库时可能丢失已有发布工具 |
| **Q12** | 是否保留 `legacy/1.6` 分支作为未来维护？ | A. 不保留（目标只留 main；1.6 历史可由 main 历史/标签追溯）；B. 例外保留（与目标冲突，需接受） | **A** | 与“只保留 main”目标直接冲突与否 |

---

## 10. 信息源与复核记录

| 来源 | 本次取到的内容/用途 | 时间/备注 |
|---|---|---|
| `DMSNF_RimWorld1.7_正式版适配审查与改进建议.md` | 全部审查结论、文件位置、严重度、P0–P2 建议、待验证项 | 414 行；本次输入依据 |
| `D:\Steam\steamapps\common\RimWorld\Version.txt` | `1.7.5041 rev1065` | 2026-12-18 复核 |
| 游戏根目录 `Assembly-CSharp.dll`、`UnityStubs.dll`、`Waylith.dll`、`Waylith.UnityCompat.dll` | FileVersion/ProductVersion：`1.7.9846.31964`、`1.0.0+957eb954...`、`1.0.0+f624e02c...` 等 | 文件版本信息读取 |
| `D:\Steam\steamapps\common\RimWorld\RimWorld.runtimeconfig.json` | `net10.0`、`10.0.15-waylithclr.dev`、`WaylithClr.LaxAssemblyBinding` 等 | 用于说明“能加载≠已验证” |
| `Source/DMSNF/Libs/**` | `Assembly-CSharp 1.7.9833.26819`、`UnityStubs 1.0.0+49a0a97f...`、`Waylith 1.0.0+00a28929...`、Harmony `3.0.0.0-rc.11` | 与游戏正式版的漂移证据 |
| DecompilerServer：`Assembly-CSharp` 1.7.9846（MVID `0632d3566b864384b0f8149388f92765`） | `Verse.Thing.DoTick()`、`Verse.LoadedLanguage.LoadData()` 反编译 | 2026-12-18 复核；确认 TickInterval 独立调度、DefInjected 目录类型解析 |
| DecompilerServer：Fortified 1.7（MVID `12d98f5870e04c969c16834f6b4c97b1`） | `Fortified.Building_WorkTableAutonomous.Tick()` 与 `TickInterval(Int32)` 反编译 | 确认 Tick 不调用基类、TickInterval 扣工作量/耗燃料；与审查文档一致 |
| RimSearcher CLI `3.2.0` + `defs.db`（`RimSearcherDataMod` 导出，2026-12-16 19:12） | 查询已加载 mod：Core、DMS Core 1.7、Fortified 1.7、Biotech/Odyssey 等；快照未包含 DMSNF/Citadel/CE，不用于对它们下 Def 结论 | 本地临时目录查询；只读 |
| 已安装模组 `About.xml`/`LoadFolders.xml`（`workshop/content/294100/3819799478`、`2887532326`、`2561619583`、`2009463077`、`3498575851`、`2890901044`、`3421959154`、`3689879335` 等） | DMS Core 1.7（3819799478）、Citadel/Fortress Industrial 1.7、Harmony 3.0.5.0、Fortified 1.7、CE 仅 1.6、Cinders/Expedition 1.7 | 2026-12-18 读取 |
| 仓库文件：`About/About.xml`、`LoadFolders.xml`、`Source/DMSNF/DMSNF.csproj`、`.github/workflows/*`、`tools/*`、`Source/DMSNF/**`、`1.7/**` | 当前元数据、引用集、CI/校验/同步/重建脚本、审查涉及代码与 XML 的现状 | HEAD `9fca0f2` 工作树；部分文件版本号见具体条目 |
| `git branch/worktree/remote`、`gh api`（2026-12-18） | 本地 4 分支/3 worktree；公开仓库仅 main（tip e61c590）；归档仓库 4 分支；公开仓库包含 package-release 等 | 只读查询；远端写操作未执行 |
| 官方手册 | **本次环境未找到可引用的 RimWorld 1.7 官方 mod 手册页面**；因此关键 API/行为判断以本机官方发行程序集反编译为第一手依据，不以记忆/二手转述下结论 | 若你提供官方手册/链接，可在执行前做交叉核对 |

**本次规划明确未做**：未运行构建/单测/validate_config/游戏启动；未修改任何代码/XML/程序集；未 commit/push/新建/删除分支；未动任何 worktree 或远端。

---

## 11. 审批栏

- [ ] 接受“增量修复（路线 A）”总体方案
- [ ] 接受第 5 节阶段划分与工作量估算
- [ ] 接受第 6 节验证/验收方案（含 A1 固定镜头测量协议）
- [ ] 接受第 7 节分支与交付方案（需先回答 Q1–Q4、Q7、Q10）
- [ ] 开放问题回复：Q1 ____；Q2 ____；Q3 ____；Q4 ____；Q5 ____；Q6 ____；Q7 ____；Q8 ____；Q9 ____；Q10 ____；Q11 ____；Q12 ____
- [ ] 其他修改意见：________________________________________________

> 审批通过后，我将从 M0 开始执行，并在每个里程碑结束后按本文件的验收项回报；任何分支/远端/worktree 删除或强制推送都会再次单独请求确认。
