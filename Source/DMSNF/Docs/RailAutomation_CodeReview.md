# 轨道自动化系统（Rail-Automation）接手代码审查报告

> 审查日期：2026-09-18
> 审查范围：`Source/DMSNF/RailAutomation/` 全部 20 个源文件 + `Source/DMSNF.Tests/` 下 3 个轨道相关测试文件 + `Docs/RailAutomation_Introduction.md` 介绍文档
> 审查模式：接手代码全量审查（非 git diff 范围），未关联 HOTL workflow 文件
> 基线版本：0.3.1 / RimWorld 1.6
> 上一份介绍文档：[RailAutomation_Introduction.md](RailAutomation_Introduction.md)

---

## 1. 范围（Scope）

### 1.1 审查的文件

**核心逻辑（3 个，纯逻辑、进单测）**
- [RailCommand.cs](../RailAutomation/RailCommand.cs) — 单格指令字节打包、附加层节点、道岔判据映射
- [RailInfrastructure.cs](../RailAutomation/RailInfrastructure.cs) — 调试日志、读网格入口、朝向→格偏移、±步长
- [DMSNF_RailDefOf.cs](../RailAutomation/DMSNF_RailDefOf.cs) — JobDef 引用

**地图组件与生命周期（2 个）**
- [MapComponent_RailCommands.cs](../RailAutomation/MapComponent_RailCommands.cs) — 主层 byte[] + 附加层 int[] 稀疏存盘、对照地图校验、工作台→收料仓反查表
- [MapInject_MapComponent_RailCommands.cs](../RailAutomation/MapInject_MapComponent_RailCommands.cs) — 每张地图注入组件 + 触发校验

**Harmony 兼容补丁（1 个）**
- [HarmonyPatches_RailCompatibility.cs](../RailAutomation/HarmonyPatches_RailCompatibility.cs) — 4 个补丁：BoundWorker、mechsOnly 放行、电量需求挂载、技能要求

**建筑侧 Comp（6 个）**
- [Comp_RailCommandSource.cs](../RailAutomation/Comp_RailCommandSource.cs) — 方向/站点建筑写指令
- [Comp_RailChargeNode.cs](../RailAutomation/Comp_RailChargeNode.cs) — 充电节点写附加层
- [Comp_RailBranch.cs](../RailAutomation/Comp_RailBranch.cs) — 道岔出口权威副本 + 判据求值
- [Comp_FeedContainer.cs](../RailAutomation/Comp_FeedContainer.cs) — 收料仓（含 Dialog_FeedFilter 进料过滤窗口）
- [Comp_AutonomousWorkbench.cs](../RailAutomation/Comp_AutonomousWorkbench.cs) — 原版台 + 自动化改装的账本补丁
- [FortifiedBenchOperator.cs](../RailAutomation/FortifiedBenchOperator.cs) — Fortified 半自动台反射助手

**机械体侧 Comp（5 个）**
- [Comp_RailRider.cs](../RailAutomation/Comp_RailRider.cs) — 寻路（轨道带动）
- [Comp_RailPowerCell.cs](../RailAutomation/Comp_RailPowerCell.cs) — 充电逻辑（机体侧）
- [Comp_RailFreight.cs](../RailAutomation/Comp_RailFreight.cs) — 装卸
- [Comp_RailWorker.cs](../RailAutomation/Comp_RailWorker.cs) — 干活地板派单
- [Comp_RailUnitId.cs](../RailAutomation/Comp_RailUnitId.cs) — 机体编号（含 Dialog_RailUnitId）

**JobDriver（2 个）**
- [JobDriver_DoStagedBill.cs](../RailAutomation/JobDriver_DoStagedBill.cs) — 普通台用仓里料做单 + StagedBillIngredientMatcher 反射匹配器
- [JobDriver_OperateAutonomousBench.cs](../RailAutomation/JobDriver_OperateAutonomousBench.cs) — 半自动台开动驱动

**界面（1 个）**
- [Dialog_RailSwitch.cs](../RailAutomation/Dialog_RailSwitch.cs) — 道岔配置 + 货物清单过滤

**单元测试（3 个）**
- [RailCommandTests.cs](../../DMSNF.Tests/RailCommandTests.cs) — 4 个测试，钉主层字节位序
- [RailBranchTests.cs](../../DMSNF.Tests/RailBranchTests.cs) — 9 个测试，钉道岔出口打包与判据映射
- [RailAuxNodeTests.cs](../../DMSNF.Tests/RailAuxNodeTests.cs) — 5 个测试，钉附加层种类位与出口位

### 1.2 验证证据

- **门禁命令**（介绍文档 §10）：`dotnet build` Release 0 警告（TreatWarningsAsErrors）、`python tools/validate_config.py`、`dotnet test` 纯逻辑 51 个测试、`dotnet format --verify-no-changes`
- **本次审查未执行上述命令**：本次为静态代码审查，未运行构建/测试。下一接手者应在动手前先跑一遍门禁，建立"绿色基线"。
- **HOTL 状态**：未发现 `.hotl/state/` 或 `.hotl/reports/` 目录，无前置 workflow 工件可参照。

### 1.3 总体规模

- 源文件 20 个，约 2700 行 C#（含大量中文注释）
- 单元测试 3 个文件 18 个测试方法（介绍文档说"当前 51 个"，差异来自其它模块的纯逻辑测试一起统计）
- 已知未完成项集中在 UI 层（见介绍文档 §11.4、§11.5、§12）

---

## 2. 检查的维度（Reviewed Dimensions）

### 2.1 计划对齐（Plan alignment）

**状态：跳过**（没有 HOTL workflow 文件、没有 spec 文件可对齐）

介绍文档 §12 自报的"未做 / 待定"清单是事实上的 backlog，本次审查把它当作隐性计划对齐基准。结论：**介绍文档自报的未完成项与代码现状一致**，没有"文档说没做但代码里偷偷做了"或反过来的漂移。

### 2.2 代码质量与设计（Code quality and design）

**已检查**：
- DRY：三个 Comp（`Comp_RailCommandSource` / `Comp_RailChargeNode` / `Comp_RailBranch`）的 `PostSpawnSetup` / `PostDeSpawn` / `PreSwapMap` / `PostSwapMap` 生命周期几乎一致（介绍文档 §12 已自报可抽共用助手）
- 错误处理：Harmony 反射失败一律软失败 + `Log.Warning` / `Log.WarningOnce`，不崩游戏
- 单元测试覆盖：纯逻辑（指令打包、附加层、判据映射）有 18 个测试钉死位序；涉及 Verse/Unity 的部分不进单测，靠门禁 + 实测
- 架构层次清晰：纯逻辑 / 地图组件 / Harmony / 建筑侧 / 机械体侧 / JobDriver / UI 各司其职

**未覆盖**：未对照 `docs/checklists/architecture-and-design.md`（仓库无此文件）

### 2.3 安全与可靠性（Security and reliability）

**已检查**：
- 存档兼容：稀疏存盘用"0 = 空"约定，`RailBranch.SetSlot` 编码让"三出口全空"打包成 0，避免幽灵记录
- 跨地图搬移：所有建筑 Comp 都实现了 `PreSwapMap` / `PostSwapMap`，先擦后写
- 数组越界：`MapComponent_RailCommands.UnpackFromSparse` 有 `index >= 0 && index < grid.Length` 防御
- 资源泄漏：`CompAutonomousWorkbench.PostDeSpawn` 在拆台时 `TryDropAll` 把持有的料吐回地面

**未覆盖**：未对照 `docs/checklists/security-and-reliability.md`（仓库无此文件）

### 2.4 性能与边界条件（Performance and boundary conditions）

**已检查**：
- 热路径：`HarmonyPatches_RailMechSkillGate` 是全游戏热路径，已用最便宜的判断（`IsMechanoid`）前置过滤
- 内存：`MapComponent_RailCommands` 用 `byte[]` / `int[]` 而非哈希，O(1) 索引
- 调用频率：机械体每踏入一格读一次指令，量级极小
- 边界：`RailBranch.Slot` 越界返回 null；`RailBranch.SetSlot` 越界忽略

**未覆盖**：未对照 `docs/checklists/performance-and-boundary-conditions.md`（仓库无此文件）

### 2.5 移除与简化（Removal and simplification）

**已检查**：
- 死代码：`CompProperties_RailFreight.enablePickup` / `enableDelivery` 两个开关从未在任何 XML 里设过（介绍文档 §12 自报）
- 冗余：`MapComponent_RailCommands.UnpackFromSparse` 末尾 `packedCells.Clear()` 在 `ExposeData` 路径上是必要的（避免下次存盘重复打包）
- 重复实现：`RailStepUtility.DeltaFromModifiers` 是 ColonialOffice §2.5.4 约定的第二份实现（介绍文档 §11.2 自报，约定本身只有一套）

**未覆盖**：未对照 `docs/checklists/removal-and-simplification.md`（仓库无此文件）

### 2.6 HOTL 治理（HOTL governance）

**状态：跳过**（无 HOTL workflow、无 risk_level 标注、无敏感数据路径）

无密钥/PII 泄漏；Harmony 补丁修改的是游戏内私有字段（`Bill.mechsOnly`、`Pawn_NeedsTracker.pawn`），不涉及外部系统。

---

## 3. 发现（Findings）

### BLOCK 级（必须修复）

无。未发现会导致崩溃、存档损坏、安全问题的阻断级缺陷。

### WARN 级（应尽快修复）

#### [WARN-01] `CompAutonomousWorkbench.LiveWorker` 未校验 `Spawned`

- [Comp_AutonomousWorkbench.cs:231-249](../RailAutomation/Comp_AutonomousWorkbench.cs#L231-L249)
- **现象**：`LiveWorker` 只检查 `lastOperator.Destroyed`，没检查 `lastOperator.Spawned`。倒地（`Downed`）但未销毁的机械体会被当作有效收尾者传给 `GenRecipe.MakeRecipeProducts`。
- **为何重要**：原版 `GenRecipe.MakeRecipeProducts` 对 `Pawn` 参数有内建假设（活、能工作）。倒地机械体可能触发未定义分支，至少会让品质曲线落到意外档位。
- **修复方向**：把判定改成 `lastOperator != null && !lastOperator.Destroyed && lastOperator.Spawned && !lastOperator.Downed`。注意第二处 fallback `return lastOperator != null && !lastOperator.Destroyed ? lastOperator : null;` 也要同步改。

#### [WARN-02] `CompAutonomousWorkbench` 的效率下限钳制不符合预期

- [Comp_AutonomousWorkbench.cs:168](../RailAutomation/Comp_AutonomousWorkbench.cs#L168)
- **现象**：`efficiency = Mathf.Max(1f, parent.GetStatValue(StatDefOf.WorkTableEfficiencyFactor, true));` 把效率下限钉在 1.0。
- **为何重要**：`WorkTableEfficiencyFactor` 低于 1（被连接设施拖累、缺料、损坏）时本应跑得更慢，这里被强制拉回 1.0，等于"效率惩罚对自动化台无效"。这看起来不像设计意图，倒像是写错了下限（应该是 `Mathf.Max(0.01f, ...)` 才对，对照同文件 [Comp_AutonomousWorkbench.cs:111](../RailAutomation/Comp_AutonomousWorkbench.cs#L111) 处理 `WorkTableWorkSpeedFactor` 时就用的 0.01）。
- **修复方向**：改成 `Mathf.Max(0.01f, parent.GetStatValue(StatDefOf.WorkTableEfficiencyFactor, true));`。改之前先和产品确认是不是有意为之（毕竟介绍文档没提）。

#### [WARN-03] `Dialog_RailUnitId` 不符合本仓库 UI 规范

- [Comp_RailUnitId.cs:62-101](../RailAutomation/Comp_RailUnitId.cs#L62-L101)
- **现象**：
  1. 没用 `ColonialOfficeUIUtility`，直接用原版 `Widgets.Label` + 全局 `Text.Font`（违反介绍文档 §11"轨道系统的窗口不自建配色"）
  2. `InitialSize => new Vector2(440f, 220f);` 写死高度（违反介绍文档 §11.3"窗口高度由内容算出来，不用手数坐标"）
  3. 介绍文档 §11.4 把这个窗口标为 ⬜"未做"
- **为何重要**：同一系统内 `Dialog_RailSwitch` / `Dialog_FeedFilter` 都按规范走了 `MeasureContentHeight` + `ColonialOfficeUIUtility`，这个窗口是孤例，未来调整色板或字体时它会漏掉。
- **修复方向**：照 `Dialog_RailSwitch` 的结构重写——`MeasureContentHeight` 算高度、`ColonialOfficeUIUtility.DrawColoredLabel` 画文字、`Widgets.TextFieldNumeric` 保留原版输入框。

#### [WARN-04] `CompRailBranch.FindAt` 与 `CompRailChargeNode.FindAt` 一致性缺陷

- [Comp_RailBranch.cs:270-288](../RailAutomation/Comp_RailBranch.cs#L270-L288) vs [Comp_RailChargeNode.cs:65-88](../RailAutomation/Comp_RailChargeNode.cs#L65-L88)
- **现象**：`CompRailChargeNode.FindAt` 过滤了 `things[i].Destroyed`，`CompRailBranch.FindAt` 没过滤。
- **为何重要**：销毁流程中（`Destroy` → `PostDeSpawn` 之间）的建筑可能仍残留在 thingGrid，道岔会拿到一个半死不活的实例。当前没炸是因为原版销毁流程足够快，但这是定时炸弹。
- **修复方向**：在 `CompRailBranch.FindAt` 的循环里加 `if (things[i].Destroyed) continue;`。

#### [WARN-05] `CompProperties_RailFreight` 两个开关从未生效

- [Comp_RailFreight.cs:13-16](../RailAutomation/Comp_RailFreight.cs#L13-L16) + 介绍文档 §12 自报
- **现象**：`enablePickup` / `enableDelivery` 在所有 XML def 中都未设置，恒为默认值 true。
- **为何重要**：要么是设计预留但从未启用（属死代码），要么是漏写 XML。两种情况都该收口：要么删，要么在 def 里显式写上。
- **修复方向**：和产品确认意图。删则移除字段 + 4 处 `Props.enableXxx` 判断；保留则在 `1.6/Defs/Things_race/DMSNF_RailMech.xml` 显式写上 `<comps><li Class="DMSNF.CompProperties_RailFreight"><enablePickup>true</enablePickup>...</li></comps>`。

### NOTE 级（可考虑改进）

#### [NOTE-01] `MapComponent_RailCommands.RailDefs()` 静态缓存跨地图共享

- [MapComponent_RailCommands.cs:250-277](../RailAutomation/MapComponent_RailCommands.cs#L250-L277)
- **现象**：`railDefs` 是 `static` 字段，第一次任何地图调用后缓存，所有地图共用。
- **影响**：DefDatabase 本身是全局的，所以缓存内容对所有地图一致，目前不会出错。但静态可变状态在测试场景、Mod 热重载场景下是隐患。
- **建议**：可改为实例字段（每张地图首次 `ValidateAgainstMap` 时填一次），或保留静态但加注释说明依赖 DefDatabase 全局性。

#### [NOTE-02] `CompRailRider.PowerCell` 缓存永不失效

- [Comp_RailRider.cs:173-189](../RailAutomation/Comp_RailRider.cs#L173-L189)
- **现象**：`powerCellResolved` 一旦 true 永不重查。
- **影响**：当前机械体 comp 不会在运行时增删，所以不会触发。但如果未来有 hediff / 装备能临时挂/摘 `CompRailPowerCell`，缓存会失效。
- **建议**：保持现状即可，但加一行注释说明"假设 comp 在机械体生命周期内不变"。

#### [NOTE-03] `CompRailWorker.TryTakeJob` 的 `failReason` 只记第一个

- [Comp_RailWorker.cs:153-353](../RailAutomation/Comp_RailWorker.cs#L153-L353)
- **现象**：`if (failReason == null) failReason = ...` 模式贯穿全函数，只保留第一台台子的失败原因。
- **影响**：玩家看到"为什么没干活"时，可能不是最关键的那条原因（比如第一台没料、第二台被人占着，显示的是"没料"）。
- **建议**：可改为"优先级最高的一条"或"全部拼接"。当前行为可接受，不强求改。

#### [NOTE-04] `JobDriver_OperateAutonomousBench.StandTicks = 240` 写死

- [JobDriver_OperateAutonomousBench.cs:30](../RailAutomation/JobDriver_OperateAutonomousBench.cs#L30)
- **现象**：4 秒站立时间写死，未暴露到 `CompProperties_AutonomousWorkbench` 或 def。
- **影响**：玩家无法调整。Mod 作者调整需要改源码。
- **建议**：低优先级。若未来开放 mod 配置再说。

#### [NOTE-05] `CompRailBranch.EvaluateOutput` 的 `itemFilter` 冗余判空

- [Comp_RailBranch.cs:148-162](../RailAutomation/Comp_RailBranch.cs#L148-L162)
- **现象**：`itemFilter != null && itemFilter.Allows(carried!)` 中的 `itemFilter != null` 是冗余的——`ItemFilter` 属性（[Comp_RailBranch.cs:69-76](../RailAutomation/Comp_RailBranch.cs#L69-L76)）已经保证非空。
- **影响**：无功能问题，只是死代码。
- **建议**：可删可不删。`EvaluateOutput` 直接读字段 `itemFilter` 而不是走属性，所以判空其实是防御 `PostExposeData` 中间态——保留也合理。

#### [NOTE-06] `Dialog_RailSwitch.DrawEnergyThreshold` 双重钳制

- [Dialog_RailSwitch.cs:227-241](../RailAutomation/Dialog_RailSwitch.cs#L227-L241)
- **现象**：`Widgets.TextFieldNumeric(fieldRect, ref value, ref energyBuffer, 0f, 100f);` 已经把输入钳制到 [0, 100]，外层 `Mathf.Max(0f, ...)` / `Mathf.Min(100f, ...)` 是冗余的。
- **影响**：无问题，只是多余调用。
- **建议**：保留也无妨——步进按钮路径不经过 `TextFieldNumeric` 的钳制，外层钳制对步进有意义。

#### [NOTE-07] 已知 UI 缺陷（介绍文档 §11.5、§12 自报）

- **现象**：5 个 gizmo 的 `icon` 为空（道岔 / 收料仓 / 机体编号按钮），原版会回退到洋红色"贴图缺失"占位，是可见缺陷。
- **影响**：玩家可见的视觉瑕疵。
- **建议**：补占位图标即可（哪怕单色 SVG 转 PNG）。这是接手后优先级最高的 UI 工作。

#### [NOTE-08] 全系统贴图是占位（介绍文档 §12 自报）

- **现象**：站点/道岔用原版地形贴图染色，轨道用原版小货架（`drawSize (2,2)` 铺在 1×1 上会溢出邻格）。
- **影响**：玩家可见的视觉瑕疵。
- **建议**：等真美术资源。介绍文档 §11.5 提的"地图内选中可视化"（`PostDrawExtraSelectionOverlays`）可以补一部分"看不出是什么、往哪走"的问题，即便贴图换了也值得留着。

---

## 4. 未覆盖的内容（What Was Not Covered）

本次审查是静态代码审查，以下内容**未在本次审查范围内**：

1. **运行时行为验证**：未启动游戏实测机械体装卸、干活、充电、道岔分流等流程；旧存档兼容性已取消要求（见 `RailAutomation_Research.md` §16）
2. **门禁命令执行**：未跑 `dotnet build` / `python tools/validate_config.py` / `dotnet test` / `dotnet format --verify-no-changes`。**接手者第一件事应是跑通这四条**，建立绿色基线
3. **XML Def 文件审查**：`1.6/Defs/Things_buildings/DMSNF_RailTrack.xml`、`DMSNF_RailStations.xml`、`1.6/Defs/Things_race/DMSNF_RailMech.xml` 等只读了介绍文档的描述，未逐字段核对 def 与 C# 代码的契约（例如 `<compClass>` 是否匹配、`<mechFixedSkillLevel>` 是否真是 20）
4. **Languages/Keyed 与 DefInjected 审查**：未核对翻译键集是否中英同步（介绍文档 §10 说 `validate_config.py` 校验，但未跑）
5. **Patches 文件审查**：`1.6/Patches/DMSNF_Patches_AutonomousWorkbench.xml` 等未读，不知道给哪些 def 挂了 `CompAutonomousWorkbench`
6. **与 Retrofit 模块的耦合验证**：`FortifiedBenchOperator.HasAutomationRetrofit` 调用 `DMS.NF.Retrofit.Harmony.DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill`，未审查 Retrofit 侧实现
7. **与 ColonialOffice 模块的 UI 集成验证**：`ColonialOfficeUIUtility` 的色板/方法签名未核对
8. **HOTL workflow 对齐**：无 workflow 文件可对齐
9. **架构/安全/性能/简化的扩展 checklist**：`docs/checklists/*.md` 在仓库中不存在，按 best-effort 完成
10. **git 历史与 PR 上下文**：未查 git log，不知道哪些是近期改动、哪些是历史遗留

---

## 5. 残留风险（Residual Risks）

1. **Fortified 反射耦合脆性**：`FortifiedBenchOperator` 反射调用 `TickInterval` / `PlayEffecter` / `StartBill` / `Notify_HauledTo` / `Finish`，并读取 `activeBill` / `prepared` / `totalWorkAmount` / `lastHandler` 字段。Fortified mod 任何一次更新改名/改签名/改字段都会让河姆渡操作半自动台失效。当前靠 `Log.WarningOnce` 兜底，不会崩，但功能会静默退化。**建议接手后立刻在 Fortified 升级路径上跑一遍 smoke test**。

2. **`WorkGiver_DoBill.TryFindBestBillIngredientsInSet` 反射同理**：`StagedBillIngredientMatcher` 反射调用原版私有方法。原版任何一次更新改名会让机械体配不出料。当前靠软失败 + 警告，不会崩。

3. **静态可变状态汇总**：
   - `MapComponent_RailCommands.railDefs`（NOTE-01）
   - `FortifiedBenchOperator.operateGiver` / `tickInterval` / `playEffecter`（反射缓存）
   - `HarmonyPatches_RailMechEnergyNeed.mechEnergyDef` / `PawnRef`
   - `Patch_Bill_PawnAllowedToStartAnew_MechsOnly.mechsOnlyRef`
   
   这些静态字段在首次解析后永不重建。Mod 热重载场景（开发期）需要警惕，运行期问题不大。

4. **`CompRailWorker` 的派单退避逻辑**：`DispatchLoopWindowTicks = 120` / `DispatchBackoffTicks = 600` 是经验值。如果未来工作台类型变化（例如有 200 tick 内必然失败的新台子），退避会误判。当前注释清晰，可接受。

5. **`MapComponent_RailCommands.ValidateAgainstMap` 跑在建筑 spawn 之前**：注释说"建筑会在 `PostSpawnSetup` 里把自己的指令写回来"，但这依赖 `PostSpawnSetup` 一定会被调到。如果有第三方代码在 `FinalizeInit` 之后、建筑 spawn 之前就读网格，会拿到空数据。当前没有这种调用方，但是隐患。

6. **`CompAutonomousWorkbench` 的 `lastOperator` 是 `Pawn` 引用**：跨地图搬移时 `lastOperator` 仍指向旧地图的机械体。`GenRecipe.MakeRecipeProducts` 用它算品质时，机械体不在同一张地图会不会有问题？未验证（依赖原版行为）。

7. **未覆盖清单（§4）本身就是残留风险**：任何一项未做的事都可能藏着未发现的问题。

---

## 6. 结论（Verdict）

### 总体评价：READY WITH WARNINGS（可接手，但有警告需尽快处理）

**理由**：

- 架构清晰、注释密度高、纯逻辑有单测钉死位序、存档格式有显式约束——这是接手友好的代码
- 没有 BLOCK 级缺陷
- 5 个 WARN 级问题中：
  - WARN-01（LiveWorker 未校验 Spawned）和 WARN-02（效率下限 1.0）是潜在的功能性 BUG，建议接手后第一周内修复
  - WARN-03（Dialog_RailUnitId 不符合 UI 规范）是介绍文档已经自报的"未做"，不算意外
  - WARN-04（FindAt 一致性）和 WARN-05（两个开关从未生效）是收口工作，可排进 backlog
- 8 个 NOTE 级问题多数是介绍文档已自报的待办（UI 图标、贴图、共用助手抽取），不算新发现

### 给接手者的建议优先级

| 优先级 | 任务 | 对应条目 |
|---|---|---|
| P0 | 跑通四条门禁命令，建立绿色基线 | §1.2 |
| P0 | 修复 `LiveWorker` 的 `Spawned` / `Downed` 校验 | WARN-01 |
| P0 | 和产品确认效率下限是不是 0.01，然后修 | WARN-02 |
| P1 | 补 `CompRailBranch.FindAt` 的 `Destroyed` 过滤 | WARN-04 |
| P1 | 决定 `enablePickup` / `enableDelivery` 的去留 | WARN-05 |
| P1 | 补 5 个 gizmo 的占位图标 | NOTE-07 |
| P2 | 重写 `Dialog_RailUnitId` 以符合 UI 规范 | WARN-03 |
| P2 | 在 Fortified / 原版更新后跑 smoke test | §5.1, §5.2 |
| P3 | 抽取三个 Comp 的生命周期共用助手 | NOTE（介绍文档 §12） |
| P3 | 等真美术资源替换占位贴图 | NOTE-08 |

### 接手者第一周建议工作流

1. 跑通门禁（P0）
2. 读完 `Docs/RailAutomation_Introduction.md` 全文（已读的话再过一遍 §9 踩坑清单）
3. 修 WARN-01 / WARN-02（P0）
4. 在游戏里造一条最小化轨道线（装货站 → 轨道 → 卸货站 + 收料仓 + 工作台 + 干活地板），实测一遍装卸与做单
5. 修 WARN-04 / WARN-05（P1）
6. 补 gizmo 图标（P1）
7. 进 backlog：WARN-03 / NOTE-07 / NOTE-08 / 抽共用助手

---

## 附录 A：审查方法论

- 全量阅读 20 个源文件 + 3 个测试文件 + 1 个介绍文档
- 按 code-review skill 的 6 维度框架（计划对齐 / 代码质量 / 安全可靠 / 性能边界 / 移除简化 / HOTL 治理）逐项检查
- 未运行任何命令、未启动游戏、未读 XML def 与 Patches 文件
- 报告输出契约遵循 `docs/contracts/code-review-output.md` 的 6 段结构（Scope / Dimensions / Findings / Not Covered / Residual Risks / Verdict）
