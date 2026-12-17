# Rail 轨道自动化设计与维护（当前主文档）

> 本文是 `RailAutomation` 系统的**当前主文档**，只记录当前有效的设计、实现与未决风险。
> 历史设计初衷与使用说明见 [`archive/RailAutomation_Introduction.md`](archive/RailAutomation_Introduction.md)；接手时的全量代码审查与风险清单见 [`archive/RailAutomation_CodeReview.md`](archive/RailAutomation_CodeReview.md)。
> 适用版本：RimWorld 1.7（2026-10-18 起路径已同步为 1.7）；模组版本基线 0.3.1。
> 核心目录：`Source/DMSNF/RailAutomation/`（31 个源文件）。
> 相关测试：`Source/DMSNF.Tests/` 下的 `RailCommandTests.cs`、`RailBranchTests.cs`、`RailAuxNodeTests.cs`、`RailBaseStationMathTests.cs`（4 个文件；全仓共 89 个测试，2026-12 统计）。

---

## 0. 阅读指南

| 想了解 | 建议阅读 |
|---|---|
| 系统一句话、核心理念 | §1、§2 |
| 指令字节/附加层/存档格式 | §4、§5 |
| 建筑与站点分别做什么 | §6、§7 |
| 工作台派单两条路径 | §8 |
| 原版兼容补丁 | §9 |
| 已知代码问题 | §12 |
| 后续改进方向 | §13 |
| 开发门禁和验证 | §14 |
| 文件索引 | §15 |

**最重要的三条约束：**

1. 不改 `RailCommand` 主层 byte 位序。
2. 不改附加层 int 位序与稀疏存档格式。
3. 不给河姆渡加原版 JobGiver / 思维树；不引入每 tick 全图扫描。

---

## 1. 一句话

河姆渡是一台**没有 AI 的工业机械体**，沿轨道被推着走；行为完全由“地板/节点的指令”决定：

- 装货站捡货；
- 轨道推进；
- 卸货站把货倒进收料仓；
- 干活地板停下来做单 / 开动半自动台；
- 岔路按电量 / 货物清单 / 机体编号分流；
- 电量不够就在充电节点停下补电。

它刻意不走原版机械体那套：思考树为空、没有 JobGiver、没有机械师主体（OverseerSubject）、没有带宽和管控。代价是自己补几处原版兼容（见 §9），好处是行为完全可预测、可验证、性能开销极小。

---

## 2. 设计目标与非目标

### 2.1 目标

- **指令驱动**：机械体不认建筑，只认地图上的指令网格。
- **O(1) 热路径**：运行期读取一格指令就是一次数组索引。
- **可验证**：位序、道岔编码、判据映射进入纯逻辑单测。
- **低性能消耗**：不做周期扫描、不做 JobGiver 轮询、不引入原版思考树。
- **可扩展**：新站点/新规则可以继续挂在现有指令模型上。

### 2.2 非目标

- 不做原版机械师管理、带宽、失控系统。
- 不让河姆渡自己找工作、巡逻、战斗、自行寻路去仓库。
- 不把轨道系统改造成全图 AI 物流系统。
- 不为“看起来先进”而引入每 tick 全图扫描。

### 2.3 当前范围之外

- 河姆渡的玩家端生成/制造流程暂不做。
- 全系统真美术资源尚未完全替换，目前使用占位贴图。

---

## 3. 机械体：河姆渡

- Def：`1.7/Defs/Things_race/DMSNF_RailMech.xml`
- `defName`：`DMSNF_Mech_RailDrone`
- 游戏内名：河姆渡 / Hemudu
- 继承：`LightMechanoid`
- `comps Inherit="False"`：剔除 `CompProperties_OverseerSubject`
- 保留原版机械体 comp：
  - `CompAttachBase`
  - `CompMechanoid`
  - `CompProperties_WakeUpDormant`
  - `CompProperties_MechRepairable`
- 本系统 comp：
  - `CompRailFreight`：装卸
  - `CompRailWorker`：干活/派单
  - `CompRailPowerCell`：电力
  - `CompRailRider`：轨道带动
  - `CompRailUnitId`：机体编号
- `mechFixedSkillLevel = 20`：同时决定技能门槛与产品品质。
- 电量沿用原版 `LightMechanoid`：
  - `MechEnergyUsageFactor` 1（约 10 能量/天）
  - `MechEnergyLossPerHP` 0.66
- 补电靠充电节点，不靠原版机械充电站。

### 3.1 当前美术资源状态

贴图文件已准备并已接入：

```text
Textures/Things/Automatroid/Hemudu_north.png
Textures/Things/Automatroid/Hemudu_east.png
Textures/Things/Automatroid/Hemudu_south.png
```

`DMSNF_RailMech.xml` 的两个 `bodyGraphicData` 当前均为：

```xml
<texPath>Things/Automatroid/Hemudu</texPath>
<shaderType>Cutout</shaderType>
<graphicClass>Graphic_Multi</graphicClass>
<drawSize>1.1</drawSize>
```

说明：

- 旧 Fabricor `maskPath` 已移除；当前不需要阵营重着色。
- `Graphic_Multi` 读取 `_north` / `_east` / `_south` / `_west`；当前文件使用下划线命名，符合要求。
- 没有 `Hemudu_west.png` 时，`Graphic_Multi.Init` 会用 east 回退并设置 `westFlipped`（`GraphicData.allowFlip` 默认 true）；实机若翻转不自然，再补 east 的水平镜像。
- 如果以后要做阵营色，再补 `Hemudu_*m` mask 资源并改回 `CutoutWithOverlay`。
- `drawSize` 先保持 1.1，进游戏验证四向、肖像、小地图后再调。

---

## 4. 指令模型

核心文件：`RailCommand.cs`。该文件不引用 Verse/Unity，单元测试工程直接链接。

### 4.1 主层：一格 1 byte

| bit | 含义 |
|---|---|
| bit0-1 | 方向（North=0 / East=1 / South=2 / West=3） |
| bit2 | 沿用进入方向 |
| bit3 | 装货 |
| bit4 | 卸货 |
| bit5 | 干活 |
| bit6 | 有附加层 |
| bit7 | 有效位 |

`RailCommand.ForKind(kind, rotationDirection)` 根据建筑种类和朝向生成指令。

### 4.2 附加层：一格 1 int

位序：

| bit | 含义 |
|---|---|
| bit0-8 | 三个道岔出口，每槽 3 bit |
| bit9-10 | 节点种类：None / Branch / Charge |

出口编码：

- 0 = 留空
- 1 = North
- 2 = East
- 3 = South
- 4 = West

“三出口全空”必须打包成 0，避免稀疏存盘留下幽灵记录。

### 4.3 道岔判据映射

`RailSwitchMath`：

- 数值判据（电量、编号）：更低 → 0、相等 → 1、更高 → 2。
- 清单判据（手中货物）：清单内 → 0、清单外 → 1、空手 → 2。

出口留空 = 没有这条支线，机械体按进入方向直行。

### 4.4 读取入口

`RailInfrastructure.cs`：

- `RailGrid.TryGetCommand(map, cell, out command)`
- `RailGrid.TryGetAux(map, cell, out node)`

调用频率是“每踏入一格一次”，量级极小。

### 4.5 存档与单测

- 主层与附加层都稀疏存盘：只记非零格的两张 int 表。
- 运行期是 `byte[]` / `int[]`，读档后第一次用到时回填。
- 位序就是存档格式；改动必须同步：
  - `RailCommandTests`
  - `RailBranchTests`
  - `RailAuxNodeTests`

---

## 5. 地图组件与生命周期

核心文件：

- `MapComponent_RailCommands.cs`
- `MapInject_MapComponent_RailCommands.cs`

职责：

- 全地图主层 `byte[]` + 附加层 `int[]`。
- 稀疏存盘：`packedCells/packedValues`、`packedAuxCells/packedAuxValues`。
- `ValidateAgainstMap()`：地图初始化时清掉没有建筑支撑的孤儿格。
- 维护“工作台 → 收料仓”反查表：
  - 派生数据，不存盘；
  - 正常生成由 `PostSpawnSetup` 登记；读档延迟到 `PostMapInit` 统一清理/重建；`BindTo` / `PostDeSpawn` 实时增删；
  - `CompFeedContainer.FindAllFor` 先查表（O(1)），未命中才扫建筑自愈。

**关键时序：**

- 校验跑在 `Map.FinalizeInit()` 收尾（此时建筑已 spawn，`PostMapInit` 也已重建收料仓反查表）；
- 读档时建筑按 `def.size.Magnitude` 从小到大 spawn；收料仓反查表必须等到全部建筑 spawn 后（`PostMapInit`）再清理/登记，不能在 `PostSpawnSetup` 里提前剪枝；
- 主层指令可由建筑 `PostSpawnSetup` 重算写回；
- 道岔出口是玩家配置的，无法重算，因此 `CompRailBranch` 自己保存权威副本，并在 spawn / 读档 / 改配置时投影回网格。

---

## 6. 建筑与站点

Def 文件：

- `1.7/Defs/Things_buildings/DMSNF_RailTrack.xml`
- `1.7/Defs/Things_buildings/DMSNF_RailStations.xml`
- `1.7/Defs/Things_buildings/DMSNF_FeedContainer.xml`

| def | 说明 |
|---|---|
| `DMSNF_RailTrack` | 可旋转四向轨道；朝向 = 推进方向 |
| `DMSNF_RailStation_Load` | 装货站：手空时捡本格 + 四邻格散落物 |
| `DMSNF_RailStation_Unload` | 卸货站：把手上的货倒进相邻收料仓 |
| `DMSNF_RailStation_Work` | 干活地板：查看相邻工作台，有活就派单 |
| `DMSNF_RailStation_Charge` | 充电节点：电量不满就停下补电，满电继续走 |
| `DMSNF_RailSwitch_Energy` | 电量道岔 |
| `DMSNF_RailSwitch_Item` | 货物清单道岔 |
| `DMSNF_RailSwitch_UnitId` | 机体编号道岔 |
| `DMSNF_FeedContainer` | 收料仓：带进料白名单与每种上限的缓冲；可绑定工作台 |

站点都不可旋转（不定义方向，沿用进入方向）。建筑只负责“生成时写指令、销毁时擦指令”。

建筑侧 comp：

- `CompRailCommandSource`：方向/站点写主层指令。
- `CompRailChargeNode`：写附加层 `Charge` + 提供充电速率。
- `CompRailBranch`：写附加层 `Branch` + 保存三出口权威副本 + 判据求值。
- `CompFeedContainer`：收料仓本体 + `Dialog_FeedFilter`。
- `FortifiedBenchOperator`：Fortified 半自动台反射助手。

---

## 7. 机械体侧组件

| 文件 | 职责 |
|---|---|
| `Comp_RailRider.cs` | 寻路（轨道带动）、阻挡宽限、退避重试、道岔选向、充电等待 |
| `Comp_RailPowerCell.cs` | 充电逻辑（机体侧）；`ShouldWaitForCharge` |
| `Comp_RailFreight.cs` | 装卸：装货站捡四邻格，卸货站倒进相邻收料仓 |
| `Comp_RailWorker.cs` | 干活地板派单；两条路径统一入口；派单退避与开动后翻篇 |
| `Comp_RailUnitId.cs` | 机体编号存储 + `Dialog_RailUnitId` |

### 7.1 `CompRailRider` 行为

- 有 `curJob` 时让位，不插手。
- 正在移动时等待。
- 读脚下指令。
- 充电节点：电量未满则停下。
- 道岔：`CompRailBranch.EvaluateOutput` → 取出口方向；出口空则直行。
- 没有进入方向（开发者直接放在站点上）则原地不动。
- 下发路径后被挡，则按 `blockedGraceTicks` / `blockedRetryTicks` 退避。

### 7.2 `CompRailFreight` 行为

- 每 `checkIntervalTicks`（默认 5）检查一次。
- 手上有货且脚下是卸货站：向四邻收料仓转移，遵守 `SpaceLeftFor`。
- 手空且脚下是装货站：捡自身格 + 四邻格的散落可搬运物。
- 卸不掉时记录原因，供检视面板显示。

---

## 8. 工作台派单两条路径

核心文件：`Comp_RailWorker.cs`。

触发条件：

- 刚踏入一格；或
- 刚干完一票。

不做周期扫描。扫描范围：自身格 + 上下左右四格。

### 8.1 普通工作台 → `JobDriver_DoStagedBill`

- 配料只从绑定收料仓取，不地图搜索、不搬运。
- 复用原版 recipe toil：
  - 造未完成品；
  - 干活；
  - 收尾。
- 必须继承 `JobDriver_DoBill`：原版 `Toils_Recipe` 多处硬转换。
- `job.placedThings` 记账“已就位”。
- 整叠消耗时先从收料仓取出，避免容器与未完成品同时引用同一件物品。
- **不要用原版 `Toils_Recipe.DoRecipeWork().FailOnDespawnedNullOrForbiddenPlacedThings(TargetIndex.A)`**：
  那条检查会读 `placedThings[i].thing.MapHeld`，而「躺在收料仓里（未 spawn）」的物品，
  `MapHeld` 要沿 `IThingHolder` 链追到 `Map`，`ThingOwnerUtility.GetRootMap` **只认 Map**，
  收料仓挂在 `ThingComp` 上、链子到父建筑（Thing）就断了 ⇒ `MapHeld` 恒为 null ⇒ 条件恒成立 ⇒
  **任务起来就失败**（料不消耗、砖不产出、每圈重派单）。改用驱动自带的
  `AnyStagedIngredientMissing`（配料落地了、还在某个 ThingOwner 里、或被驱动为“配料独占”主动拿出来）。
- 普通台路线不再依赖单一的 `TargetIndex.C`；配料可以来自一个或多个收料仓。

### 8.2 Fortified 半自动台 → `JobDriver_OperateAutonomousBench`

- 目标：`Fortified.Building_WorkTableAutonomous`，但**不是所有这类台都能直接走**：
  - **DMS 原生 Fortified 生产设施**（`DMS_AutofacturerBenchBase`，不在 `AutomatableWorkbenchSettings` 名单里）：
    它们本来就需要操作员，河姆渡按操作员路线操作；台子自己不会 tick，由驱动替它推 `TickInterval` / `PlayEffecter`；
  - **被 XML 静态转成 Fortified 的可自动化工作台**（`TableMachining`、`FabricationBench`、两个第三方台）：
    **必须已安装「自动化改装」**。没装时河姆渡直接拒绝派单（`DMSNF_RailWorker_NeedAutomation`），
    绝不由驱动替它推工作量——类被静态改写不代表已经自动化。
- 已安装自动化改装的台子流程：
  1. 从收料仓 `Notify_HauledTo` 进料；
  2. `StartBill(bill, thing, handler)` 开动；
  3. 站几秒“演”一下；台子的进度由 Retrofit 的 tick 门禁（`AutomatableBenches`）接管。
     `StandTicks = 240`（约 4 秒）是**设计常量**，不是配方参数，也不参与存档；改动时同步本节与 §20。
  4. 段末有人调 `Finish(handler)`（机械体下一次路过时接手）。
- **已有 activeBill 时不再要求收料仓或新配料**（F9）：`!prepared` 由任一河姆渡接手 `Finish`
  （装载下一段或产出）；DMS 原生设施 `prepared` 时由河姆渡替它推 `TickInterval`。
  这条路径解决了“多段台账中途仓空 / 一次性台账原料耗尽后产物永远不弹出”。
- 新开一单才要求绑定收料仓：没绑仓时不再退回 `DMS_Operate`（F3），而是直接拒绝。

### 8.3 已移除：`CompAutonomousWorkbench`

历史方案曾试图给“原版类工作台”补一套 DMSNF 自己的自动化账本。  
后续全量 Retrofit 研究确认：所有带 `Automatable` 标签的工作台都已被 Retrofit 补丁转成 `Fortified.Building_WorkTableAutonomous`，Fortified + Retrofit 路径已经承担自动化。  
`CompAutonomousWorkbench` 没有可达目标，P0 清理已删除该 comp、相关 XML patch 与 Keyed 文本。

### 8.4 三个关键防护

- 先 `pawn.CanReserve(bench)`，再 `StartJob`，否则原版会红字 `TryMakePreToilReservations() returned false...`。
- 派单退避：同一台台子 2 秒内再次派单 → 跳过 10 秒，避免“起来就死”循环。
- 开动后通知 `CompRailWorker.NotifyKickOffFinished`：本格别再找活，等轨道带走。

### 8.5 与「自动化改装」（Retrofit）的边界

- 「自动化改装」承诺“使工作台支持自动任务处理”，但改装挂的是 comp，**改不了 Thing 的类**。Retrofit 的 XML 补丁把名单内工作台的 `thingClass` 静态改成 `Fortified.Building_WorkTableAutonomous`，真正的自动化门禁在运行期：`CompRetrofittable` → `AutomatableBenches` → `DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill`。
- **类 == Fortified ≠ 已自动化**：没装改装的名单内工作台只是被静态转了类，`AutomatableBenches` 里没有它们，Fortified 的自动 tick 也不会跑；`Comp_RailWorker` 必须查 `HasAutomationRetrofit` / `CanOperateAutomatically`，不能只查类。
- 装了改装后：Retrofit 的 Tick 补丁只对 `AutomatableBenches`（可自动化改装名单）生效，台子自己按 tick 扣工作量；河姆渡只负责投料 + `StartBill` + 陪几秒，**绝不能双推 `TickInterval`**（会双倍扣量 / 翻倍产出）。
- DMS 原生 Fortified 设施（烧结炉、ICS、洁净台、生化反应器）不在 `AutomatableWorkbenchSettings` 名单内，没有自动化改装门禁，河姆渡按操作员路线替它们推 `TickInterval` / `PlayEffecter`。

---

## 9. 原版/机械体兼容补丁

文件：`HarmonyPatches_RailCompatibility.cs`。

| 补丁 | 目的 |
|---|---|
| `Patch_Bill_ProductionWithUft_BoundWorker` | 机械体没有 `workSettings`，读 `Bill_ProductionWithUft.BoundWorker` 会 NRE；补机械体分支 |
| `Patch_Bill_PawnAllowedToStartAnew_MechsOnly` | 让“仅限机械体”的台账对河姆渡放行；临时把 `mechsOnly` 置 false 再还原 |
| `HarmonyPatches_RailMechEnergyNeed` | 原版电量需求要求 `OverseerSubject != null`；只为带 `CompRailRider` 的机械体补挂 `Need_MechEnergy` |
| `HarmonyPatches_RailMechSkillGate` | 原版技能要求要求被机械师控着 + 工作类型表；此处改用 `mechFixedSkillLevel` |
| `Patch_MechWorkUtility_AnyWorkMechCouldDo_Rail` | 让工作台配方显示原版“仅机械体 / AnyMech”选项，避免 rail mech 无 `mechEnabledWorkTypes` 时选项被隐藏 |

---

## 10. 界面（UI）

规范（窗口色板与控件约定）见 [ColonialOffice.md](ColonialOffice.md) §2.5.2 与 §2.5.4，轨道系统不自建一套：

- 轨道系统窗口不自建配色，统一使用 `DMSNF.ColonialOffice.ColonialOfficeUIUtility`（`internal static`，同程序集加 `using` 即可）。那套暖调暗色 v2.1 是本仓库的唯一规范色板，见 [ColonialOffice.md](ColonialOffice.md) §2.5.2。
- 窗口形态照 `Dialog_DMSColonialOfficeColonyScope`：普通原版 `Window`，不设 `doWindowBackground = false`、不写自定义窗框，在调色板里画文字与控件。
- 窗口高度由内容算出来，不用手数坐标；只用 `Text.LineHeightOf(font)`（纯数组查表、不依赖 GUI 上下文），**不要用 `Text.CalcHeight`**（那个走 `GUIStyle`）。唯一会换行的段落用 `DrawBriefDescription`，封顶 3 行，按 3 行上限预留。
- **同一套几何只能算一处**：窗口高度、列位置等测量/绘制调用点都调同一个方法（道岔窗口是 `MeasureContentHeight()`，收料仓窗口是 `RowColumns(...)` + `ScrollbarWidth`），不在调用点手写偏移。历史踩坑：道岔窗口高度漏算出口行最后行距；收料仓表头用 `inner.width`、数据行用 `viewRect.width`，表头与数据错列 20px。
- 输入框保留原版 `Widgets.TextFieldNumeric`（暗色界面尚未样式化输入框），编号、阈值需要直接跳到某个值。
- **± 步进**：`RailInfrastructure.RailStepUtility.DeltaFromModifiers()`——无修饰键 ±1、Shift ±10、Ctrl（macOS 为 Command）±5，Shift 与 Ctrl 同时按下取较大档 ±10，点击那一刻读 `Event.current`。这是 [ColonialOffice.md](ColonialOffice.md) §2.5.4 约定的第二份实现（原实现是 `Page_MaterialAllocation` / `Page_ProcurementContract` 的页面私有方法）。控件形态为 `DrawSmallStepButton(rect, "−"|"+", enabled)` + 居中读数，到量程两端按钮置灰。道岔的电量阈值（0–100）与编号比较值均已加 ±；收料仓单种上限（1–100000）量程太大未加。
- **判据输出号 0/1/2 不上界面**：它们是 `RailCommand` 指令协议与存档格式里的内部编号（§4），玩家只需要语义。界面行标一律用 `OutputHint(index)`（“电量低于设定值”/“清单内”/“编号更小”等），检视面板同样按语义列。`DMSNF_RailSwitch_Output`（“输出 {0}”）已删除，不要恢复。

已改造的窗口：

| 窗口 | 状态 |
|---|---|
| `Dialog_RailSwitch`（道岔配置） | 已改造：三个出口各一行、行标为语义、右侧五段方向选择（北/东/南/西/空，段下标与 `RailDirection` 枚举对齐）、三个出口各用一档 accent 色；电量阈值与编号比较值带 ± |
| `Dialog_FeedFilter`（收料仓进料过滤） | 已改造：标题/提示/三列表头/列表/底栏；表头与数据行共用列几何；空列表用 `DrawChannelEmptyState`；移除与清空用 `SpecDanger` 危险色；含卸货优先级行（± 步进） |
| `Dialog_RailUnitId`（机体编号） | 已改造：定义在 `Comp_RailUnitId.cs` 内（没有独立文件），使用 `ColonialOfficeUIUtility` + `MeasureContentHeight()` + 原版数字输入框 + ± 步进 |
| `Dialog_RailSwitchFilter`（道岔货物清单） | 已知限制：主体是原版 `ThingFilterUI`，只能换标题；要换皮需自行重写物品选择器 |
| `Dialog_RailControlHub` / `Dialog_RailDiagnostics` / `Dialog_RailBaseStation` | 已接入 ColonialOffice UI：统一入口、线路体检、基站管理 |

只读诊断（均在检视面板打开时扫描小范围，不参与运行期 tick）：

- 装货站：显示相邻可捡物品数量与缓冲提示；过滤开启时显示状态与允许种类数。
- 干活地板：显示相邻工作台数量、有清单数量、已绑收料仓数量。
- 卸货站：显示相邻收料仓数量。
- 方向轨道：显示当前朝向（`DMSNF_RailStation_DirectionInspect`）。
- 道岔 / 充电节点 / 收料仓 / 机体编号 / 基站 / 机械体：各自检视状态（过滤、优先级、绑定、编号、归属、携带物等）。

已实现的可视化与图标：

- 地图内选中可视化：站点作用范围（`Comp_RailCommandSource.PostDrawExtraSelectionOverlays`）、道岔出口连线（`Comp_RailBranch`）、收料仓 ↔ 工作台绑定线（`Comp_FeedContainer`）、机械体路径预览（`Comp_RailRider`）、基站停靠格高亮（`Comp_RailBaseStation`），均带 `RailDrawGuard` 兜底；全局轨道方向箭头由轨道控制中心开关（`MapComponent_RailCommands.MapComponentDraw`）。
- gizmo 图标：玩家可见按钮均已填 `TexCommand` 原版图标兜底（道岔、收料仓、装货过滤、机体编号、基站、控制终端等），不再出现空的 `icon`（原版会把 `icon == null` 回退成洋红色缺失贴图）；专用图标与正式贴图仍待补（TODO `RA-005` / `RB-001`）。
- 全库同类备注：`icon` 为空的原版回退问题在轨道系统之外已无玩家可见项（原 `FoldableSolarArray` 一处已随 2026-11 清理批次 `NF-6` 删除）；剩余空 `icon` 仅出现在 `Prefs.DevMode` 下的开发者按钮（如基站 DEV gizmo），不计入玩家可见缺陷。

未完成 / 已知问题：

- `Dialog_RailSwitchFilter` 只能换标题（见上表）。
- 专用 gizmo 图标与轨道 / 站点 / 基站正式贴图未到位，当前为 `TexCommand` 与占位贴图。
- 检视面板已补站点基础状态与方向轨道朝向；后续新增站点或字段时需同步补。

---

## 11. 性能边界

- 运行期热路径：`RailGrid.TryGetCommand` / `TryGetAux`，每踏入一格一次。
- 机械体没有 JobGiver，不参与原版思考树轮询。
- `CompRailRider` 只在无任务、未移动时尝试下发路径。
- `CompRailFreight` / `CompRailPowerCell` 按间隔检查，不是每 tick 重活。
- `CompRailWorker` 只在踏入新格或刚干完一票时看活，不做周期扫描。
- 建筑写/擦指令只在 spawn / despawn / 换图时发生。
- 新增功能必须遵守：
  - 不新增每 tick 全图扫描；
  - 叠加层只画可见区域或选中线路；
  - 诊断/仿真只在按钮/窗口打开时运行；
  - 新持久数据必须有确定默认值；当前为开发期，旧存档兼容不作为要求。

---

## 12. 代码审查发现与当前状态

> 历史审查见 [`archive/RailAutomation_CodeReview.md`](archive/RailAutomation_CodeReview.md)；下表状态已按 2026-12 源码核对更新，仍存在的风险见 §12.5。

### 12.1 WARN 级

| 条目 | 问题 | 状态 |
|---|---|---|
| WARN-01 | `CompAutonomousWorkbench.LiveWorker` 未校验 `Spawned` / `Downed` | 已解决：P0 清理中随 `CompAutonomousWorkbench` 整体删除 |
| WARN-02 | `WorkTableEfficiencyFactor` 下限被钳成 1.0，疑似应为 0.01 | 已修复：改为 0.01 |
| WARN-03 | `Dialog_RailUnitId` 不符合 UI 规范 | 已修复：改用 `ColonialOfficeUIUtility` + 内容计算高度 + ± 步进 |
| WARN-04 | `CompRailBranch.FindAt` 未过滤 `Destroyed` | 已修复：跳过 Destroyed |
| WARN-05 | `enablePickup` / `enableDelivery` 从未在 XML 设置 | 已收口：`DMSNF_RailMech.xml` 显式写为 true |

### 12.2 NOTE 级

- `MapComponent_RailCommands.railDefs` 静态缓存跨地图共享。
- `CompRailRider.PowerCell` 缓存永不失效。
- `CompRailWorker.TryTakeJob` 的 `failReason`：已改为按优先级保留最相关原因（RA-010）。
- `JobDriver_OperateAutonomousBench.StandTicks = 240`：已收口为设计常量，见 §8.2 / §20。
- `CompRailBranch.EvaluateOutput` 的 `itemFilter != null` 冗余判空：已删除（RA-013）。
- `Dialog_RailSwitch.DrawEnergyThreshold` 双重钳制：保留，± 步进路径不经过 `TextFieldNumeric`，仍需外层钳制。
- gizmo 图标：玩家可见按钮已用原版 `TexCommand` 图标兜底；专用图标待补（RA-005 / RB-001）。
- 全系统贴图是占位（轨道为原版小货架 `drawSize (2,2)`，站点为原版地形贴图染色；基站为占位贴图）。
- 三个 Comp 生命周期逻辑重复：已抽出 `CompRailGridProjector`（RA-008）。
- `RailDebugLog.Log(...)` 先拼串再判开关：已收口，调用点先判 `RailDebugLog.Enabled`（RA-009）。
- 测试工程只链接纯逻辑源码；新逻辑想进单测必须切成不依赖 Verse 的函数。

---

### 12.3 已解决：`CompAutonomousWorkbench` 与 Retrofit 的职责冲突

**历史问题：**

- Retrofit 补丁已经把 `TableMachining`、`FabricationBench`、`FT_TableConcreteMixer`、`VFE_TableMachiningLarge` 转成 `Fortified.Building_WorkTableAutonomous`。
- RailAutomation 曾额外给这些台子挂 `DMSNF.CompProperties_AutonomousWorkbench`，但该 comp 在这些 Fortified 台上永远不会启动，只会显示误导性的“自动化台”文本。

**P0 清理：**

- 删除三个 `DMSNF_Patches_AutonomousWorkbench*.xml`。
- 删除 `Comp_AutonomousWorkbench.cs`。
- `Comp_RailWorker` 只保留两条路径：普通台 `JobDriver_DoStagedBill`，Fortified 台 `JobDriver_OperateAutonomousBench`。
- 删除 `DMSNF_AutoBench_Idle` / `DMSNF_AutoBench_Working` / `DMSNF_RailWorker_AutoRunning` 等不再使用的 Keyed。
- 自动化的唯一职责路径确认为：**Fortified 台 + Retrofit 的 `StartBill` / `TickInterval` / 自动化门禁**。

### 12.4 已踩过的坑（实现约束）

- **稀疏存盘里 0 = “这格没数据”**：打包编码必须让“空”是 0（道岔出口最初写成“0=北”，结果“出口 0=北、其余留空”正好打包成 0，被静默丢掉）。
- **位序就是存档格式**：改主层/附加层位序必须同步 `*Tests`。
- **容器里的物品 `Spawned == false`**：原版很多分支只处理“地上的物品”（造未完成品时配料会重复存档，已有全局补丁）。
- **读档时不要在 `PostSpawnSetup` 清理“尚未 spawn 的工作台”**：RimWorld 读档时建筑按 `def.size.Magnitude` 从小到大 spawn，`1x1` 收料仓可能先于 `3x1` 工作台；此时 `!bench.Spawned` 会把有效绑定误判为失效并永久解绑。绑定反查表在 `PostMapInit`、即全部建筑 spawn 完成后重建（F10.2）。
- **复用原版 recipe toil**：驱动者必须继承 `JobDriver_DoBill`（`Toils_Recipe` 有 4 处硬转换）。
- **直接 `StartJob` 而不先 `CanReserve`**：原版红字 + 半状态坏任务（§8.4）。
- **XML 里的枚举值写错**只有进游戏读 def 才炸（`ParseHelper.FromString` 抛异常、整个 def 加载失败）⇒ `tools/validate_config.py` 已加对应检查。
- **机械族没有 `skills`**（原版只给 Humanlike 建）⇒ 技能要求只能靠 `mechFixedSkillLevel` + 技能门槛补丁。
- **Fortified 自动台**：`StartBill` 是启动开关；`TickInterval` / `PlayEffecter` 是 protected，需要反射取（`FortifiedBenchOperator` 缓存委托）。
- **标签 / 文案**：新增 Keyed 键必须中英同步（`validate_config.py` 校验键集一致）。
- **收料仓内物品 `MapHeld == null`**：holder 链只到 `ThingComp`；不要用依赖 `MapHeld` 的原版检查（§8.1、§17.8）。

### 12.5 残留风险

1. **Fortified 反射耦合脆性**：`FortifiedBenchOperator` 反射调用 `TickInterval` / `PlayEffecter` / `StartBill` / `Notify_HauledTo` / `Finish`，并读取 `activeBill` / `prepared` / `totalWorkAmount` / `lastHandler`。Fortified 更新改名、改签名或改字段都会让河姆渡操作半自动台失效；当前靠 `Log.WarningOnce` 兜底，不崩但会静默退化。已加 `FortifiedBenchUtility.ValidateReflection` 与开发者菜单「DMSNF: 轨道反射自检」（RA-006），升级 Fortified / RimWorld 后先跑自检。
2. **`WorkGiver_DoBill.TryFindBestBillIngredientsInSet` 反射同理**：`StagedBillIngredientMatcher` 反射调用原版私有方法，原版更新改名会让机械体配不出料；当前软失败 + 警告，不崩。
3. **静态可变状态**：`MapComponent_RailCommands.railDefs`、`FortifiedBenchOperator` 的反射缓存、Harmony 补丁的静态字段在首次解析后不重建；当前假设 ThingDef 与 comp 在 spawn 后不变（RA-012 已注释说明）。Mod 热重载或运行期注入 / 移除 ThingDef、comp 时需手动失效。
4. **派单退避是经验值**：`DispatchLoopWindowTicks = 120` / `DispatchBackoffTicks = 600`。若未来出现 2 秒内必然失败的新台子，退避会误判；当前注释清晰，可接受。
5. **收料仓 holder 链语义**：`物品 → CompFeedContainer → ThingComp.ParentHolder(=null)`，仓内物品 `MapHeld == null`、`Spawned == false`。轨道驱动已绕开依赖 `MapHeld` 的原版检查，但第三方逻辑若假设仓内物品可按地图物品处理会出问题。
6. **`RailDrawGuard` 仍是临时兜底**（RA-003）：绘制异常被捕获、当帧降级为不画该层；拿到真实堆栈定位后应删除 `RailDrawGuard.cs` 与各处 `try/catch`。
7. **近期实现待实测**：基站 v2、输入仓硬过滤、装货站过滤、卸货优先级、多仓聚合供料、总览与体检等均已实现但未完成实机验证（见 `TODO_RailAutomation.md`）。

## 13. 后续研究方向

### 13.1 易用性与规划体验

优先级较高：

1. **轨道划线工具**：已接入原版 `DrawStyleCategoryDef`（`DMSNF_RailLine`，只含 `Line`）+ `Designator_Build` 自动朝向 Prefix；拖拽高亮/幽灵/蓝图/撤销复用原版。待实机验证，L 形仍分两次拖拽。
2. **建设预览**：箭头、下一格方向、是否接上已有轨道。
3. **地图叠加层**：已实现选中时的站点范围、道岔出口连线、收料仓 ↔ 工作台绑定、机械体路径预览；全局方向箭头已接入轨道控制中心开关。
4. **选中机械体的路径预览**：已完成基础版：选中机械体时模拟最多 40 格路径并绘制；遇到低电充电点或断头停止。
5. **道岔规则预设**：已完成基础预设菜单：全部直行 + 每个出口语义 → 四个方向的一键套用。
6. **线路体检**：已完成基础窗口：断头、道岔出口指向无轨道、装货站无缓冲、卸货站无收料仓、干活地板无工作台/清单/绑定仓。
7. **收料仓绑定辅助**：高亮半径内工作台。
8. **机体编号窗口重做**：已完成，符合 ColonialOffice 规范 + ± 步进。
9. **统一入口**：已完成：`DMSNF_Control_Terminal` 的“轨道操控” gizmo + `Dialog_RailControlHub`，统一打开道岔/收料仓/编号，并承载全局方向叠加层与线路体检入口。
10. **线路元数据 / 线路编辑器**（后期）：将编辑器数据编译回现有 `byte` / `int` 枚举，运行期不变。

### 13.2 材料供应问题

现状：

- 河姆渡的卸货目标与工作台供料来源是 `CompFeedContainer`。
- `CompFeedContainer` 目前不是原版 haul destination。
- `CompRailFreight.TryPickup` 已经能捡起装货站自身格 + 四邻格的 `Spawned` 物品，包括普通 stockpile / 储物架上的物品。

已评估并撤回的方案：

- ~~新增 `Building_FeedContainer : Building, IHaulDestination, IThingHolder`。~~
  - 撤回原因：引入新建筑类/新兼容层，兼容性风险高。
- ~~在 `CompFeedContainer` 上增加 `railOnlyBench`。~~
  - 撤回原因：给现有核心 comp 增加持久状态与工位策略，耦合面变大。

当前推荐的低风险方向：

- 不新增建筑；
- 在装货站旁边放普通原版小型储物架 / 1x1 stockpile 作为缓冲；
- 殖民者按原版逻辑把原料搬到缓冲；
- 河姆渡经过装货站时从四邻格直接捡货；
- 主仓库可以留在任何地方；
- 已实现装货站检视面板只读提示：统计四邻可捡物品，并提示可在旁边放小型储物架 / stockpile 作为缓冲。

### 13.3 抢单问题（殖民者抢 Fortified / 工作台 operate）

现状：

- `Fortified.WorkGiver_DoAutonomousBill : WorkGiver_DoBill`。
- 人类殖民者与河姆渡最终都会经过 `Bill.PawnAllowedToStartAnew`。
- 现有 `Patch_Bill_PawnAllowedToStartAnew_MechsOnly` 已能让“仅限机械体”的 bill 对人类关闭、对河姆渡开放。

已评估并撤回的方案：

- ~~在 `CompFeedContainer` 上增加 `railOnlyBench` 并按工位拦截。~~

当前推荐的低风险方向：

- 优先使用原版 `Bill.mechsOnly`（界面上的“仅机械体 / AnyMech”）：
  - 不新增 comp；
  - 不新增每工位状态；
  - 对普通 WorkGiver 和 Fortified WorkGiver 都生效。
- 已实现：
  - `Patch_MechWorkUtility_AnyWorkMechCouldDo_Rail` Prefix：对工作台配方返回 true，让原版 `AnyMech` 选项显示。
  - 实际放行仍由现有 `Patch_Bill_PawnAllowedToStartAnew_MechsOnly` 控制。
- 待实机验证：
  - 普通工作台与 Fortified 台的清单界面是否出现 `AnyMech`；
  - 设为 `AnyMech` 后殖民者是否不接单、河姆渡是否能接单。
- 不建议：
  - 给河姆渡加 JobGiver；
  - 让河姆渡离轨去仓库搬运；
  - 用强制抢占/取消殖民者任务来解决。

### 13.4 Adaptive Storage Framework 兼容性研究

结论：**可共存，不崩，但功能不互通。**

证据要点：

- `AdaptiveStorage.ThingClass : Building_Storage, ISlotGroupParent, IStoreSettingsParent, IHaulDestination, ITransformable, IThingHolder`。
- `ThingClass.GetDirectlyHeldThings()`：
  - 未 spawn 时返回 `StoredThings`；
  - spawn 后返回 `ThingCollection.Empty`。
- `ThingCollection : ThingOwner`，但故意覆写：
  - `TryAdd(Thing, int, bool)` 返回 0；
  - `TryAdd(Thing, bool)` 返回 false。
- 实际入仓走 `ThingCollection.Add(Thing, IntVec3/StorageCell)`。
- ASF 有 Harmony 补丁把 `StoringAdaptiveStorage() != null` 的物品从 section layer / overlay drawer 中隐藏。
- 轨道系统：
  - `CompRailFreight.TryDeliver` 只认 `CompFeedContainer`；
  - `CompRailFreight.TryPickup` 只捡 `thing.Spawned` 的地图物品；
  - `CompRailWorker` 通过 `CompFeedContainer.FindAllFor(bench)` 找供料（可多个仓）。
- 因此：
  - ASF 存储不能直接作为轨道收料仓；
  - 河姆渡不能从 ASF 中取货；
  - 河姆渡不能往 ASF 中卸货；
  - 通用 `TryGetInnerInteractableThingOwner` / `TryTransferToContainer` 对 ASF 不可靠。
- 如果以后要兼容，只能做**可选的软适配器**，使用 ASF 自己的 `Accepts` / `HasCapacityForThing` / `ThingCollection.Add`，并隔离在独立模块中；当前不建议进入核心。

### 13.5 Wastelandlizard shabby logistics 启示

该模组采用“中央数量仓储 + 输入/输出端口 + 自动化控制器”架构：

- `MapComponent_MEStorage`：
  - `Dictionary<ThingDef, int>` 数量存储；
  - `totalCapacity`；
  - `ItemLimit` min/max；
  - `Add` / `TryConsume` / `CanAdd`。
- `Comp_MEInput`：
  - 每 `workInterval`（60 tick）扫描小半径；
  - 销毁物品并转成网络数量；
  - 受上限和总容量限制。
- `Comp_MEOutput`：
  - 每 60 tick 从网络取出并生成物品；
  - 支持 `OutputMode.Deposit` / `Drop`。
- `Comp_MElimit`：配置每种物品 min/max。
- `Comp_AutonomousController`：
  - 自动绑定面前 3 格内工作台；
  - 直接遍历 `billStack`；
  - 从网络用 `TryReserveIngredientsForRecipe` 找料；
  - 自己维护 `currentRecipe` / `workProgress`，绕过原版 WorkGiver 和 `PawnAllowedToStartAnew`；
  - `NetworkMode.Online/Offline`、`OutputMode.Deposit/Drop`。

**可借鉴：**

- 中心化数量仓储与 min/max 限制；
- 输入/输出端口分离；
- 小半径 + 60 tick 间隔扫描；
- 在线/离线、存入/掉落等模式开关；
- UI 侧的频道/限额/配方选择窗口。

**不建议直接照搬：**

- 虚拟物质网络/传送会削弱河姆渡“物理轨道运输”的身份；
- 自动化控制器绕过原版工作分配，若与 `CompRailWorker` 同时操作同一工作台，可能竞争/双跑；
- 直接操作 `billStack` 的兼容性风险高于当前派单路径。

**长期可选方向：**

- 如果要做中央物流缓冲，必须作为独立可选模块；
- 必须明确工作台独占权（预留、标志或统一控制器），避免和 `CompRailWorker` 冲突；
- 运行期仍应保持事件驱动 + 小范围扫描。

---

## 14. 开发门禁与验证

### 14.1 门禁命令

```powershell
dotnet build Source/DMSNF/DMSNF.csproj -c Release
python tools/validate_config.py
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj
dotnet format Source/DMSNF.Tests/DMSNF.Tests.csproj --verify-no-changes
```

要求：Release 0 警告（`TreatWarningsAsErrors`）、配置校验通过、纯逻辑测试通过、格式无 diff。

### 14.2 游戏内最小验证线

建议每次改动后跑：

0. 快路径：开发者模式 → Actions → `DMSNF` → **生成轨道自动化演示**（见 §17），
   它会一次性摆好"装货站 → 道岔·清单 → 卸货站 + 收料仓 → 干活地板 + 切石桌 → 基站停靠格"的闭环，
   放好河姆渡、基站并预装制造材料，直接跳到第 5 步观察。
1. 装货站 → 轨道 → 卸货站 + 收料仓 + 工作台 + 干活地板。
2. 普通台：料从收料仓进入，复用原版 toil 完成。
3. Fortified 半自动台：进料 → `StartBill` → 站几秒 → `Finish` 或自动跑完。
4. 自动化改装：Fortified 台由 Fortified + Retrofit 路径自动跑完并产出（不再有 DMSNF 自建 `CompAutonomousWorkbench` 路径）。
5. 基站：河姆渡经过停靠格自动入库、充电、维修、自动放出；基站制造一炉新河姆渡。独立充电节点如需回归测试，可用开发者模式生成。
6. 三类道岔：电量 / 清单 / 编号。
7. 存档 / 读档 / 跨图。
8. ASF：确认不崩、不误捡/误卸；如果未做适配，确认轨道忽略 ASF 存储。
9. WLSL：如果同时启用，确认同一工作台不会被其控制器和河姆渡同时操作。

### 14.3 单测原则

- 纯逻辑（位序、出口编码、判据映射、步长等）进 `DMSNF.Tests`。
- 涉及 Verse/Unity 的部分不进单测，靠门禁 + 实机 smoke test。
- 新逻辑若想进单测，先切成不依赖 Verse 的纯函数。

---

## 15. 文件索引

> 本节列的是**文件名**。项目里多数文件带 `Comp_` 前缀，但对应 C# 类名通常没有下划线，例如：
> `Comp_RailRider.cs` → `CompRailRider`；`Comp_FeedContainer.cs` → `CompFeedContainer`。
> 具体以源码中的 `public class` 为准。

### 15.1 纯逻辑

- `RailCommand.cs`：朝向枚举、指令 byte、附加层、道岔出口、判据映射。
- `RailInfrastructure.cs`：调试日志、读网格入口、朝向→格偏移、± 步长。
- `DMSNF_RailDefOf.cs`：JobDef 引用。
- `RailBaseStationMath.cs`：基站容量 / 自动入库 / 制造进度 / 自动放出的纯逻辑（被单测直接链接）。

### 15.2 地图组件与生命周期

- `MapComponent_RailCommands.cs`：主层/附加层、稀疏存盘、对照地图校验、反查表。
- `MapInject_MapComponent_RailCommands.cs`：地图注入 + 校验触发。
- `RailDrawGuard.cs`：叠加层绘制异常兜底（临时诊断层，见 RA-003）。

### 15.3 Harmony 补丁

- `HarmonyPatches_RailCompatibility.cs`：BoundWorker、mechsOnly、电量需求、技能要求。
- `HarmonyPatches_RailDesignator.cs`：轨道拖拽铺设自动朝向；只对 `DMSNF_RailTrack` 生效。

### 15.4 建筑侧

- `Comp_RailCommandSource.cs`：方向/站点写指令。
- `Comp_RailChargeNode.cs`：充电节点写附加层 + 速率。
- `Comp_RailBranch.cs`：道岔权威副本 + 判据求值。
- `Comp_FeedContainer.cs`：收料仓 + `Dialog_FeedFilter`。
- `Comp_RailBaseStation.cs`：河姆渡基站（归属、停靠入库、充电/维修、制造）。
- `Comp_RailLoadFilter.cs`：装货站过滤 + `Dialog_RailLoadFilter`。
- `Comp_RailGridProjector.cs`：建筑指令网格投影生命周期基类（RA-008）。
- `FortifiedBenchOperator.cs`：Fortified 反射助手。

### 15.5 机械体侧

- `Comp_RailRider.cs`：轨道带动。
- `Comp_RailPowerCell.cs`：充电逻辑。
- `Comp_RailFreight.cs`：装卸。
- `Comp_RailWorker.cs`：干活派单。
- `Comp_RailUnitId.cs`：机体编号 + 归属管理 + `Dialog_RailUnitId`（同文件定义）。
- `Comp_RailControlTerminal.cs`：控制终端 gizmo 入口（打开轨道控制中心）。

### 15.6 JobDriver

- `JobDriver_DoStagedBill.cs`：普通台用仓里料做单 + 反射匹配器。
- `JobDriver_OperateAutonomousBench.cs`：半自动台开动驱动。

### 15.7 UI

- `Dialog_RailSwitch.cs`：道岔配置 + `Dialog_RailSwitchFilter`（货物清单过滤）。
- `Dialog_RailControlHub.cs`：轨道控制中心（统一入口 + 全局叠加层开关 + 体检入口）。
- `Dialog_RailDiagnostics.cs`：线路体检窗口。
- `Dialog_RailBaseStation.cs`：基站管理窗口。

### 15.8 测试

- `RailCommandTests.cs`
- `RailBranchTests.cs`
- `RailAuxNodeTests.cs`
- `RailBaseStationMathTests.cs`

### 15.9 开发者工具

- `RailAutomation/Debug/RailDemoKit.cs`：Dev 演示的布局与搭建（清场、摆放、配道岔、绑仓、建单、生成机体）。
- `RailAutomation/Debug/DmsnfDebugActions_RailDemo.cs`：开发者菜单入口（`DMSNF` 分类）。

---

## 16. 维护约定

- 改动 `RailCommand` 位序/附加层位序 → 必须同步单测。
- 新增站点/道岔 → 必须同步：
  - `RailCommandKind` / `RailAuxKind`；
  - XML def；
  - 中英 Keyed / DefInjected；
  - 文档 §4、§6。
- 新增 UI → 遵守 `ColonialOfficeUIUtility` 规范与几何单一来源原则。
- 新增兼容补丁 → 只对带 `CompRailRider` / `CompRailWorker` 的机械体生效；先做最便宜判断。
- 新增材料/物流方案 → 禁止在运行期加入每 tick 全图扫描。
- 新增持久状态 → 必须有确定默认值，并保证新档 `ExposeData` / `PostLoadInit` 往返一致；当前开发期不要求旧存档兼容。
- 任何 RailAutomation 玩家可见功能更新 → 必须同步更新 Dev 演示生成器（`RailDemoKit`）与 §17 验证清单。

---

## 17. Dev 演示生成器（一键生成完整演示）

**入口**：开发者模式 → Actions → 分类 `DMSNF` → `T: DMSNF: 生成轨道自动化演示 (Rail demo)`
（工作台固定为**切石桌**：原版普通工作台、路线① `JobDriver_DoStagedBill`、免电、岩石块 → 石砖）

> **半自动台（Fortified）不提供演示入口**：这类台子（机械加工台等）的"自动化"必须由**玩家自己装「自动化改装」**。
> 在没装改装的 Fortified 台上跑演示只会得到假象：Fortified 的检视文本只看 `activeBill`、不看是否装了改装，
> 于是"没改装却显示自动化工作中"；而河姆渡每趟只能替它推进 4 秒工作量（单段 5000~10000），实际推不动。
> 正确用法：玩家自己装好改装 → 台子自己跑 → 河姆渡路过时只"按按钮"（见 §8.2、§17.8）。

**干什么**：以鼠标格为中心，在 11×6 的脚印里**强制清场**后就地搭一整套能自己跑起来的演示：
1 台玩家阵营河姆渡、1 台切石桌、1 台收料仓、1 台范欧电池、1 台河姆渡基站，以及一条 25 格的环线
（装货站 / 道岔·清单 / 卸货站 / 干活地板）。旧 (8,0) 充电节点已替换为普通轨道，并在 (8,-1) 放基站，
使停靠格正好落在 (8,0)。所有建筑 `SetFaction(Faction.OfPlayer)`。

### 17.1 布局（相对锚点，x 向东、z 向北）

| 格 | Def / 朝向 | 说明 |
|---|---|---|
| (0,0) | `DMSNF_RailTrack` 东 | 河姆渡在这里生成（必须落在方向轨道上） |
| (1,0) | `DMSNF_RailStation_Load` | 装货站；**本格**放 1 块砂岩（机械体踩上来先捡自己这一格） |
| (2,0) | `DMSNF_RailSwitch_Item` | 道岔·清单，清单 = `ChunkSandstone` |
| (3,0) | `DMSNF_RailStation_Unload` | 卸货站；北邻 (3,1) 是收料仓 |
| (4,0)/(6,0)/(7,0)/(9,0) | `DMSNF_RailTrack` 东 | |
| (5,0) | `DMSNF_RailStation_Work` | 干活地板，正好是切石桌的交互格 |
| (8,0) | `DMSNF_RailTrack` 东 | 基站停靠格；配合 (8,-1) 的北向基站，`InteractionCell` = 此格 |
| (8,-1) | `DMSNF_RailBaseStation` 北 | 基站；输入仓预装 `75 Tungsteel + 1 ComponentIndustrial` |
| (10,0)/(10,1) | `DMSNF_RailTrack` 北 | 东南角 + 右侧 |
| (10,2) | `DMSNF_RailTrack` 西 | 东北角 |
| (1..9,2) | `DMSNF_RailTrack` 西 | 西行返回道 |
| (0,2)/(0,1) | `DMSNF_RailTrack` 南 | 西北角 + 左侧 |
| (2,1) | `DMSNF_RailTrack` 北 | 道岔"清单外"出口的绕行支线（空手**不**走这条） |
| (3,1) | `DMSNF_FeedContainer` | 绑定到切石桌（同时是卸货站四邻） |
| (4..6,1) | `TableStonecutter`（中心 (5,1)，朝北） | 3×1；交互格 = (5,0) |
| (1,1) | （料） | 装货站正北的砂岩块 |
| (1,-1) | （料） | 装货站正南的砂岩块（脚印因此向南多出一行） |
| (8,3)-(8,4) | `VanometricPowerCell` | 切石桌免电；基站需要电，因此电源同时承担基站供电 |

### 17.2 道岔出口

**三个出口都直行（东）**，保证每一圈都经过卸货站与干活地板。

| 判据输出 | 语义 | 出口 |
|---|---|---|
| 0 | 清单内（手里拿着本次原料） | 东 → 直行去卸货站 |
| 1 | 清单外（拿着别的东西） | 东 → 直行（理由见下） |
| 2 | 空手 | 东 → **必须直行** |

两种"配支线"的配法都在实机上翻过车：

- 出口 2（空手）配支线：北侧小环不经过卸货站与干活地板，空手机械体会被永久困在小环里，
  仓里再有料也不会去工作台（首版就是这个配法，实机表现"一直转圈、不干活"）。
- 出口 1（清单外）配支线：拿着别的东西在小环上**无限空转**（日志反复刷 `分岔 输出 1 → North`），
  玩家完全看不出发生了什么。直行时它只是"手上一直拿着东西"，
  机械体随后停在原地报 `跳过一次找活：手上还拿着东西`——看得见、把那份料搬走即可恢复。

> 北侧支线轨道仍然铺着，给想实验的玩家改配置用（把某个出口改成 North 即可）。
> 但它**只在支线上另有站点/接料点时才成立**，否则就是一条绕远路的小环。

几何自检（纯脚本模拟）：满手路径 24 步闭环、依次经过 4 个站点 + 1 个基站停靠格；空手路径 8 步回到装货站；无断头格。

### 17.3 生成顺序与"生成即生效"

- **不用** `Sketch` / `PrefabDef`：这套演示要在 spawn 之后配道岔、绑仓、加台账、生成机体，
  逐格 `GenSpawn.Spawn` 拿 `Thing` 引用做后处理最直接。
- 轨道建筑在 `PostSpawnSetup` 里自己写指令网格（`CompRailCommandSource` / `CompRailBranch` / `CompRailChargeNode`），
  所以**摆放顺序天然安全**，不需要手工重写 `MapComponent_RailCommands`。
- 顺序：清场 → 电源 → 轨道 → 站点 → 基站 → 工作台 → 收料仓 → `BindTo` → 道岔 `SetSlot` →
  台账（变体配方 + `mechsOnly` + `Forever`）→ 三份原料（一格一份）→ 河姆渡 → 编号 1 → 设归属基站 → 基站预装制造材料 →
  **自动选中**（落地即可看路径预览）。
- 建筑用 `ThingMaker.MakeThing` + `GenSpawn.Spawn(Thing, ...)` **强制**落位（`GenSpawn.Spawn(ThingDef, ...)`
  会过 `CanSpawnAt` 的地形承载/交互格检查，不满足时静默返回 null），落位后立刻 `SetFaction(Faction.OfPlayer)`
  ——`Building.SetFaction` 会同步 `map.listerBuildings`，否则建筑不进 `allBuildingsColonist`。
- 河姆渡必须生成在**方向轨道**格上（(0,0) 朝东）：站点是 `inheritDirection`，没有"上一格方向"就永远不动。
- `Bill.mechsOnly` 是私有字段（`MechsOnly` 只读），按仓库既有做法用 `AccessTools.FieldRefAccess` 写入。

### 17.4 决策记录

| 项 | 选择 | 理由 |
|---|---|---|
| 工作台 | `TableStonecutter`（路线①，免电） | 配方 `Make_StoneBlocksAny`（1 岩块→20 砖，无研究前置）；半自动台路线不演示（那类台子的自动化必须由玩家装改装获得） |
| 道岔判据 | 清单（岩石块） | 能真分流，不是摆设 |
| 绕行支线 | 要 | 空手机体抄近路回装货站，道岔有可见行为 |
| 电源 | 白送 `VanometricPowerCell` | 换成电动台子时不用再补电力 |
| 机体电量 | 满电 | 立刻跑起来；用基站 DEV gizmo 损伤/耗电后再测充电、维修和自动放出 |
| 充电节点 | 从演示移除，只从 Dev 演示移除 | 基站已成为玩家侧充电方案；`DMSNF_RailStation_Charge` 在正常游戏中仍可建造 |
| 基站 | (8,-1) 北向，停靠格 (8,0) | 直接替换旧充电节点；现有河姆渡归属它，预装 75 Tungsteel + 1 ComponentIndustrial |
| 放置 | ToolMap 工具：左键确定 + 强制清场 | 先进入放置模式再点位置；直接盖过去，不做占用检查 |
| 阵营 | 全部 `SetFaction(Faction.OfPlayer)` | 不然收料仓反查、玩家工具、家园区都不认 |
| 一键清除 | 不做 | 需要时用开发者工具自行清理 |

### 17.5 实机验证清单

1. 生成后河姆渡沿环线东行，在 (1,0) 捡起砂岩块（三块料分别在 (1,0)、(1,1)、(1,-1)）。
2. (2,0) 道岔：拿着块 → 东；(3,0) 卸进收料仓。
3. (5,0) 干活地板：切石桌每次出 20 块砂岩砖；做完等轨道带走，不原地反复接单。
4. 岩石块用完后空手在 (2,0) 走北支线回装货站。
5. 满电满血河姆渡经过 (8,0) 时应直接路过，不自动入库；点击基站的 DEV gizmo“让归属河姆渡低电”后，它下一圈到达 (8,0) 时应自动入库、补电、放出，且放出后必须离开该格才恢复自动入库。
6. 选中基站，确认窗口能看到制造材料 `75 Tungsteel + 1 ComponentIndustrial`，且“开始制造”可用；无料时按钮应禁用并给出原因。
7. 打开基站的 DEV gizmo，测试填料、加制造进度、完成制造、清空输入、强制放出。
8. 模组设置里打开"轨道调试日志"，逐条对照装货 / 分岔 / 卸货 / 开动 / 基站入库 / 基站放出 / 制造日志。

### 17.6 首版踩坑与修正（实机反馈）

| 现象 | 根因 | 修正 |
|---|---|---|
| 点菜单就直接在原地生成 | 用了默认 `DebugActionType.Action` | 改 `ToolMap`：先进入放置工具，左键才落位 |
| 建筑像"别人家的" | `GenSpawn.Spawn` 不设阵营，`SetFaction` 也没调 | `SpawnBuilding` 里统一 `SetFaction(Faction.OfPlayer)` |
| 料块被扔到隔壁格子 | 空格子 `GetMaxItemsAllowedInCell` = **1**，4 块堆一格会被系统挤走 | 每格只放 1 块，摆在装货站本格 + 正南 + 正北 |
| 河姆渡只在支线转圈、始终不干活（第一次） | 料块被挤到装货站四邻之外 → 捡不到 → 永远空手 → 道岔走"空手"出口 | 同上一行的料位修正；四邻格全部落在强制清场范围内 |
| 河姆渡只在支线转圈、始终不干活（第二次） | 道岔把**空手**出口配成北侧支线，而支线不经过卸货站/干活地板 → 空手机械体永远到不了工作台，仓里有料也不去做单 | 出口改为：清单内 / 空手都**直行**，只有"清单外"才走支线；另加开发者模式下的"没派单原因"日志 |
| 派单日志每圈都打、料却永不消耗、砖永远不出（第三次） | `JobDriver_DoStagedBill` 用了原版 `FailOnDespawnedNullOrForbiddenPlacedThings(TargetIndex.A)`：它拿 **TargetIndex.A（切石桌）**当容器去校验，而且 `placedThings[i].thing.MapHeld` 对"仓里未 spawn 的物品"恒为 null（`GetRootMap` 只认 Map）→ 任务起来立刻判失败 | ①`TargetIndex.C` 指向收料仓；②fail 条件换成驱动自带的 `AnyStagedIngredientMissing`（只看"容器还在 + 东西还在容器里"） |

> 关于"河姆渡没有 Craft 能力"：机械体确实没有技能表，但 `Bill.PawnAllowedToStartAnew` 对
> `p.IsColonyMech` 会改用 `RaceProps.mechFixedSkillLevel`（本模组 = 20），
> 而 `Bill.allowedSkillRange` 默认就是 `(0, 20)`，所以技能门槛能过；
> `mechsOnly` 由 `Patch_Bill_PawnAllowedToStartAnew_MechsOnly` 临时放行。
> 真正的堵点是**料没进收料仓**，而不是技能。

### 17.7 验收只看日志（P3-0）

改完或重开游戏后，只要在 `Player.log` 里 grep `[DMSNF]`，就能判定"演示跑没跑通"，不需要盯着屏幕：

| 日志行 | 含义 | 期望 |
|---|---|---|
| `[DMSNF] 轨道演示已生成 @ …：变体=…，台子=…，清单数=1，单据=…，收料仓绑定=True，地面料=3 份（…），机械体=…` | 生成自检 | 每次生成 1 条；`收料仓绑定=True` 必须为真 |
| `[DMSNF] 已派单（普通台/半自动台）：河姆渡 1 → …（配方，料 N 项）` | 派单成功 | 每做一单 1 条 |
| `[DMSNF] 工序完成（普通台/半自动台）：…` | **这一单真的做完了**（产物已落地） | 与"已派单"条数一致 |
| `[DMSNF] 干活地板没派单：河姆渡 1 @ (5,0) —— 收料仓里没有配料` | 待料（正常） | 只在原料用完后出现 |
| `[DMSNF] 干活地板没派单：… —— 台子已被别人预约 / 当前不可用于做单 / 没有活可做 …` | 真异常 | 出现即需要排查 |
| `[DMSNF] 没活：… 没绑收料仓（本 mod 不替它去地图上搬料）` | 半自动台没绑仓（F3 后不再派单） | 需要玩家把仓放到台子附近并绑定 |
| `[DMSNF] 卸不掉：河姆渡 1 周围没有仓接收 …（种类被过滤或已满），继续带着走` | 收料仓不收这种货 | 见 §18.2：把该货搬离装货站，或换/加一个收得下它的仓 |
| `[DMSNF] 轨道叠加层绘制异常：…` | 叠加层绘制抛错（含堆栈，F4 兜底） | 把这一行连同堆栈发出来，用来定位空引用 |

肉眼证据：路线①在 (5,0) 堆出石砖（1 岩块 = 20 砖）；路线②堆出零件（12 钢 = 1 零件）。
台账是 `Forever`，所以原料用完后往装货站旁再丢一份原料就会继续跑。

### 17.8 P3 决策记录

- **双变体（P3-1）→ 已撤回（P3-1b）**：曾加过"机械加工台（半自动台）"入口，实机证明是错的：
  ① 该台被本模组补丁静态转成 `Fortified.Building_WorkTableAutonomous` 并挂 `ModExtension_AutoWorkTable`，
  于是**没装自动化改装也会显示 Fortified 的"自动工厂机"文本**（`GetInspectString` 只看 `activeBill`；
  `GetGizmos` 只看 `curWorkAmount`），语义与观感都不对；
  ② 河姆渡每趟只能替它推进 `StandTicks = 240` tick，而单段工作量是 5000~10000（`workAmountPerStage`），
  一趟绕环 20~30 秒 ⇒ 需要 20 多趟 / 8~10 分钟才出第一个产物，实机表现就是"完全推不动"；
  ③ 由于单子迟迟不结束，`FeedBenchAndStartBill` 每趟还会重复把 12 份料 `Notify_HauledTo` 搬进台子内仓。
  ⇒ **该入口已删除**，工作台固定切石桌。
- **半自动台的正确定位（P3-1c）**：玩家自己给台子装「自动化改装」（`CompRetrofittable.InstallRetrofit`）后，
  `FortifiedBenchOperator.HasAutomationRetrofit` 为真 ⇒ `JobDriver_OperateAutonomousBench` 只喂料 + `StartBill` + 陪几秒就走，
  剩下的由台子（Fortified + Retrofit 的 tick 门禁）自己跑完 —— 这正是"河姆渡只按按钮"的原始设想。
  **没装自动化改装的名单内工作台，河姆渡现在直接拒绝派单**（F7，见 §18.4）：XML 把 `TableMachining` /
  `FabricationBench` 静态转成 Fortified 类，类不能作为"已自动化"的证据；此前河姆渡会替它推
  `TickInterval` / `Finish`，实机表现为"没装改装也自动造出产品"。
  注意该路线要求台子**通电**（新版 Fortified 的 `TickInterval` 前置 `CanRun => Power == null || Power.PowerOn`）。
- **成品落点（P3-2）**：产物由原版 `FinishRecipeAndStartStoringProduct` 放在**工作台交互格**（= 干活地板 (5,0)），
  这是原版行为、不可避免；本演示**不额外加 stockpile**，因为那会引入"机械体搬运到仓"这条未验证路径，
  且演示的核心是"轨道 → 收料仓 → 工作台"闭环。产物堆在交互格不影响通行（物品不挡路）。
- **不加小储物架（P3-2）**：岩块 `stackLimit = 1`，储物架会把物品变成"仓内物品"，
  与 `CompRailFreight.TryPickup`（只扫地面格）存在口径风险；当前"一格一份"的料位已实机验证可用。
- **收料仓 holder 链（P3-3）**：**不改**。`物品 → CompFeedContainer → ThingComp.ParentHolder(=null)` 到不了 `Map`，
  所以仓内物品 `MapHeld == null`；已用驱动自带的 `AnyStagedIngredientMissing` 绕开原版那条依赖 `MapHeld` 的检查。
  给 `CompFeedContainer` 加 `ParentHolder => parent.Map` 只能修 `MapHeld`、修不了 `SpawnedOrAnyParentSpawned`，
  且会让原版把"仓内物品"当"图上的物品"，收益不明、风险不明 ⇒ 维持"仓内物品不在图上"的语义并在本节声明。
- **本地一条龙门禁（P3-4）**：新增 `tools/verify-all.ps1`（构建 → 重新部署 → 制品一致性 → 单测 → 配置校验 → 格式）。
  CI（`.github/workflows/ci.yml`）本来就已经覆盖这些步骤，本次把它固化成本地一条命令。

## 18. 实机修复记录（F1–F10）

配套阅读：§17.8（P3 决策）、§14.2（游戏内最小验证线）。所有现象都用 `Player.log` 里的 `[DMSNF]` 行判定。

### 18.1 半自动台没绑收料仓 → 不再派单（F3）

**现象**：给机械加工台（`Fortified.Building_WorkTableAutonomous`）写了台账，但**没在台子附近放收料仓并绑定**。
`Player.log` 反复出现：

```
[DMSNF] 操作员任务：河姆渡 1 → 机械加工台（HaulToCell，无收料仓，走 Fortified 原流程）
```

机械体接了 `HaulToCell`（Fortified 派给小人的搬运工单）之后秒退/原地空转，表现就是"它一直在干活地板旁边
傻站、什么都不做"。

**原因**：没绑仓时旧代码会"退回 Fortified 自己的操作员流程"（`DMS_Operate` 工种，`WorkGiver_DoAutonomousBill`），
把工单整个交给 Fortified 去算。那套工单是给**小人**写的；机械体锁在轨道上，接到搬运类任务必然失败。

**修复**：直接拒绝并给出原因（`DMSNF_RailWorker_NoContainer`）；同时删掉 `FortifiedBenchOperator.TryBuildOperatorJob` /
`OperateGiver` 及随之失效的三个 Keyed 文案。

> **玩家须知**：半自动台**必须**绑收料仓（默认半径 4 格，见收料仓的"绑定"gizmo）。河姆渡不替台子去地图上搬料——
> 这是刻意的：机械体只能在轨道上走，任何"去地图上找料"的路线都会卡死。

### 18.2 装货站是"照单全收"的（F6，设计如此）

`CompRailFreight.TryPickup` 的判据是"相邻格上可搬运、未被禁止的**任意**物品"，不筛种类、不筛质量。
种类筛选只发生在**卸货**那一步（收料仓自己的 `allowedItems`）。所以：

- 把钢铁、尸体之类丢在装货站旁边，机械体照样装上车；
- 到了卸货站，收料仓不收这种货（被过滤或已满）⇒ 打印
  `[DMSNF] 卸不掉：… 周围没有仓接收 …（种类被过滤或已满），继续带着走`，货**一直拿在手上**；
- 而"手上还拿着东西"会把这个机械体之后的所有找活都挡掉（`跳过一次找活：手上还拿着东西`）。

⇒ 结论：**装货站旁边只放本次要加工的原料**；要同时收多种料，就分多条线（每条线一个装货站 + 一组站点）。
这也解释了"玩家把钢丢在演示场地旁边 → 整个演示停摆"的现象。

### 18.3 叠加层绘制加兜底诊断（F4）

**背景**：本模组在"选中铺轨建筑 / 打开全局方向叠加层"时曾出现一次**没有托管堆栈**的空引用崩溃——
Unity 的 `RegisterUECatcher` 只记下 `NullReferenceException` 这一句，没有调用栈，排查完全没有线索。
（已排除 tick 路径：`TickList.Tick` 会把每个东西的 `DoTick()` 包起来并打出 `Exception ticking ...`；也排除了 OnGUI。）

**处理**：新增 `RailDrawGuard`，包住五个 `PostDrawExtraSelectionOverlays`（站点作用范围、道岔出口、
收料仓连线、路径推演、基站停靠格）和 `MapComponent_RailCommands.MapComponentDraw`：

```csharp
try
{
    …原绘制逻辑…
}
catch (System.Exception ex)
{
    RailDrawGuard.Report("道岔出口 Comp_RailBranch", parent, ex);
}
```

- 出错时用 `Log.ErrorOnce` 打印**带堆栈**的错误，同一对象只报一次（日志关键词：`轨道叠加层绘制异常`）；
- 这一层叠加图当帧不画，不让它把整局游戏带走（丢的只是画线，不碰任何模拟逻辑）。

**这是诊断用的临时兜底**：拿到堆栈、定位并修掉真正的空引用之后，应当把 `RailDrawGuard.cs` 和全部
`try/catch` 一起删掉，恢复"绘制出错就暴露出来"的默认行为。要验证它到底抓到了什么，
就在开着全局叠加层、选中铺轨建筑的情况下复现崩溃，然后 grep `轨道叠加层绘制异常`。

### 18.4 没装自动化改装的 Fortified 工作台不再被河姆渡自动操作（F7）

**现象**：机械加工台（`TableMachining`）没有安装「自动化改装」，但河姆渡仍把它当半自动台操作：
`[DMSNF] 已派单（半自动台）：…`，随后 `TickInterval` 被驱动替它推进，最终产出成品。

**根因**（Retrofit 自动化实现 × 河姆渡执行的全量检查）：

- `1.7/Patches/DMSNF_Patches_RetrofitableWorkbenches.AutomatableVanilla.xml` **无条件**把 `TableMachining` /
  `FabricationBench` 的 `thingClass` 替换成 `Fortified.Building_WorkTableAutonomous`，并挂
  `ModExtension_AutoWorkTable`；
- Retrofit 真正的自动化门禁是运行期的 `CompRetrofittable` → `AutomatableBenches` →
  `DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill` / `Patch_Fortified_WorkTableAutonomous_TickCallBase`；
- `Comp_RailWorker.TryTakeJob` 却只用类判断 `FortifiedBenchOperator.IsAutonomousBench(things[j])`，
  没查 `HasAutomationRetrofit`，于是没装改装的 `TableMachining` 也进了 `TryTakeAutonomousJob`；
- `JobDriver_OperateAutonomousBench` 在 `!selfRunning` 分支替台子调 `TickBench` / `Finish`，
  把 Retrofit 门禁完全绕开；
- 另外 `AutomatableBenches` 是 **static `HashSet<Thing>`**，而 `Thing` 默认的 `Equals/GetHashCode`
  按 `thingIDNumber + def` 做值比较；该集合会跨读档/重开游戏存活，旧条目的 ID 与新台子碰撞时，
  会把没装改装的新台子误判成"已在集合里"（同一进程内反复测试时尤其危险）。已改为**引用相等**比较器。

**修复**：

- `DMS_Operate_AutomationRetrofitHelper.AutomatableBenches` 改用引用相等比较器，跨档不再因
  `thingIDNumber` 碰撞误判"已装改装"。
- `FortifiedBenchOperator` 新增 `RequiresAutomationRetrofit` / `CanOperateAutomatically`：
  - 不在 `AutomatableWorkbenchSettings` 名单内的 DMS 原生 Fortified 设施仍允许操作员路线；
  - 名单内的工作台必须先装自动化改装，否则 `CanOperateAutomatically == false`。
- `Comp_RailWorker` 在进入 Fortified 路线前检查 `CanOperateAutomatically`，不通过则记
  `DMSNF_RailWorker_NeedAutomation` 并拒绝派单。
- `JobDriver_OperateAutonomousBench` 增加防御性 fail 条件，旧存档/被强制启动的任务也不会再替没改装的台子推工作量。
- `Dialog_RailDiagnostics` 增加"相邻工作台没有安装自动化改装"的体检项。

**回归要点**：没装改装的 `TableMachining` / `FabricationBench` 现在只显示失败原因，不再出现
`已派单（半自动台）`，也不会产出；装上自动化改装后才恢复"投料 + 开动 + 台子自跑"。

### 18.5 读档后轨道机械体卡在站点（F8）

**现象**：读档时河姆渡停在装货站 / 卸货站 / 干活地板 / 道岔 / 充电节点上，之后不再前进。

**原因**：`Comp_RailRider.hasLastDirection` / `lastDirection` 是纯运行期字段，读档后恒为 `false`；
站点这类 `inheritDirection` 格没有方向来源，`CompTick` 直接 `return`，机械体永远不会离开这一格。

**修复**：给 `Comp_RailRider` 增加 `PostExposeData`，持久化
`railHasLastDirection` 与 `railLastDirection`。站点上的机械体读档后能接着按原方向走。

### 18.6 收尾/续跑与迟到注入重建（F9）

**收尾/续跑**：Fortified 台 `activeBill != null` 时，不再经过 `TrySelectStagedBill`
（它要求收料仓里有新配料）。改为新路径：

- `!prepared`：任何河姆渡都可以接手 `Finish`，装载下一段或产出；
- `prepared` 且台子不自跑（DMS 原生设施）：河姆渡替它推 `TickInterval`；
- 已装自动化改装且 `prepared`：台子自跑，河姆渡让路。

这修掉了“多段台账中途仓空、或一次性台账原料耗尽后停在 `prepared=false`，产物永远不弹出”的问题。

**迟到注入重建**：`MapComponent_RailCommands` 增加 `RebuildRuntimeCaches()`，并在
`MapInject_MapComponent_RailCommands` 中区分：

- 组件本次才注入：按地图当前 Thing 列表完整重建主指令层 + 附加层；
- 组件已存在：常规 `ValidateAgainstMap()`；若发现“有轨道建筑但主层全空”，兜底转重建。

**驱动加固**：`JobDriver_OperateAutonomousBench` 先校验 `job.bill is Bill_Production`，
`StartBill` 成功建立 `activeBill` 后才转入配料，避免开单失败时把料困在台子内仓。

**API 统一**：新增 `DMS.NF.Retrofit.FortifiedBenchUtility`，Rail 侧不再自己维护
自动化门禁与 `TickInterval` / `PlayEffecter` 反射，统一委托 Retrofit。

### 18.7 修复批的验证方式

- `tools/verify-all.ps1` 全绿（构建 / 制品一致 / 单测 / 配置校验 / 格式）；
- 修前修后的 `Assemblies/DMSNF.dll` 都与对应源码的可重复构建结果逐字节一致（便于二分定位）；
- 游戏内只看 `Player.log`：演示跑通 = `已派单（普通台）` 与 `工序完成（普通台）` 成对出现（§17.7）。

### 18.8 普通台收尾离轨 / 收料仓读档掉绑定（F10）

#### 18.8.1 普通台收尾创建 `HaulToCell`

**现象**：普通切石桌完成一单后，河姆渡不是留在干活地板等轨道，而是走向物品架/储存区；离开轨道后 `Comp_RailRider` 因 `curJob != null` 让位，搬运结束已在轨外，`TryGetCommand` 失败，表现为“冲出轨道”后卡住。

**根因**：`JobDriver_DoStagedBill` 复用原版 `FinishRecipeAndStartStoringProduct`。原版在 `list.Count > 0`、`GetStoreMode()` 不是 `DropOnFloor`、找到有效 `SlotGroup`、且负重 > 0 时，会 `TryStartCarry` + `StartJob(HaulToCell)`，把当前收尾 job 切走。

**修复**：`JobDriver_DoStagedBill` 捕获原版 `finish.initAction` 并包装：

1. 保存 `Bill_Production.GetStoreMode()` / `GetSlotGroup()`；
2. 临时 `SetStoreMode(DropOnFloor, null)`；
3. `try` 调用原版 `initAction`；
4. `finally` 还原：
   - `SpecificStockpile + 有效 group`：精确还原 mode + group；
   - `SpecificStockpile + null group`：规范化为 `DropOnFloor`；
   - 其他情况：`SetStoreMode(mode, null)`。

同时在 `Comp_RailWorker.TrySelectStagedBill` 排除 `Bill_Mech`，避免机械孕育账单进入普通台驱动。

#### 18.8.2 多仓绑定后读档掉绑定

**现象**：收料仓绑定切石桌后保存再加载，收料仓显示未绑定。

**根因**：多仓重构把绑定改为 `List<Thing>`，并在 `CompFeedContainer.PostSpawnSetup(respawningAfterLoad: true)` 中立即调用 `PruneBoundBenches()`。RimWorld 读档时建筑按 `def.size.Magnitude` 从小到大 spawn：`1x1` 收料仓先于 `3x1` 切石桌，`!bench.Spawned` 把尚未 spawn 的有效工作台误判为失效并永久移除。

**修复**：读档时 `CompFeedContainer.PostSpawnSetup` 不清理、直接返回；新增 `PostMapInit()`，等所有建筑 spawn 完成后统一 `PruneBoundBenches()` 并重建“工作台 → 收料仓”反查表。非读档正常 spawn 仍即时重建。

**验收**：

- 普通台完成一单不再出现 `HaulToCell`，河姆渡留在干活地板，短暂 Wait 后继续沿轨道走；
- `BestStockpile` / `SpecificStockpile` 完成后账单 UI 设置保持，指定仓 group 不丢；
- 收料仓绑定切石桌 → 保存 → 读档，绑定仍在；再做一单仍正常取料；
- 机械孕育台不会走普通台派单路径。


---

## 19. 河姆渡基站（新阶段规划）

> 状态：规划已收敛，待实现。
> 关联研究：`DMS_UAVBasis`。
> 贴图占位：DMS Drone Platform 的 `Drone_Platform.png` / `Drone_Platform_Pan.png`。

### 19.1 定位

基站只负责**河姆渡个体**的管理，不负责轨道网络本身的管理。

- 道岔、收料仓、轨道站点仍然靠各自的就地 gizmo 配置；
- 有没有基站，都不影响轨道网络的可管理性；
- 基站只负责：
  - 归属管理；
  - 制造河姆渡；
  - 停靠入库；
  - 存放；
  - 充电；
  - 维修；
  - 部署。

### 19.2 已取消的设计

- **不做自动返航**；
- **不做全图召回**；
- **不做 RecallMode / 召回状态**；
- **不做系统寻路**。

河姆渡回基站的过程完全由玩家铺设的轨道和设置的道岔决定。

### 19.3 归属（HomeStation）

#### 19.3.1 语义

归属是**管理归属**，不是导航目标。

```text
HomeStation = 这台河姆渡由哪个基站负责：
  - 制造来源
  - 停靠入库目标
  - 存放位置
  - 充电 / 维修位置
  - 容量占位
```

它不影响：

- 平时沿哪条轨道走；
- 哪个道岔怎么分流；
- 什么时候干活。

#### 19.3.2 默认规则

- 制造出来的新河姆渡，自动归属生产它的基站；
- 一般情况下所有河姆渡都有归属基站；
- 没有归属基站时：
  - 河姆渡照常沿轨道工作；
  - 无法停靠入库；
  - 不会被基站窗口管理；
  - 需要玩家手动指定归属。

#### 19.3.3 手动设置

选中河姆渡：

```text
gizmo：设置归属基站
```

FloatMenu 显示当前地图所有基站及占用：

```text
基站 A     1/2
基站 B     2/2（已满）
```

选择后：

- 旧基站释放容量；
- 新基站占用容量；
- 河姆渡的 `HomeStation` 改为新基站。

#### 19.3.4 基站被摧毁

- 基站的输入材料和存放中的河姆渡掉到附近；
- 已部署且归属该基站的河姆渡：
  - 清除 `HomeStation`；
  - 发玩家通知；
- 玩家手动把河姆渡重新指定给其它基站。

### 19.4 容量

每台基站：

```text
capacity = 2
```

容量计数包括：

1. 已部署且归属该基站的河姆渡；
2. 存放中的河姆渡；
3. 正在制造的河姆渡。

制造开始时预占槽位，避免超容量。

### 19.5 制造

#### 19.5.1 研究前置

```text
DMS_UAVBasis
```

#### 19.5.2 单台成本

```text
75 Tungsteel
1 ComponentIndustrial
```

#### 19.5.3 制造参数

```text
制造工作量：10000 tick
耗电：250W
```

#### 19.5.4 流程

1. 玩家通过基站窗口下达“制造河姆渡”；
2. 材料必须已在基站输入容器中；
3. 检查容量、材料、电力；
4. 开始制造时扣除材料；
5. 制造期间：
   - 每 tick 累积 `workDone`；
   - 基站电力可用时累积；
   - 断电时暂停；
6. `workDone >= 10000` 后：
   - 生成新的 `DMSNF_Mech_RailDrone`；
   - 自动归属当前基站；
   - 默认存入基站 holder；
7. 取消制造：
   - 材料退回基站输入容器。

#### 19.5.5 参考 DMS 实现

参考 DMS `DMS_TrashBin_Base` / `DMS_Drone_Trashpan`：

- `CompMechPlatform` 使用 `ThingOwner innerContainer` 存材料；
- 通过 float menu 让殖民者搬运材料；
- `TrySpawnPawns` 检查材料、生成 pawn、扣除材料；
- 平台被毁时处理内部单位。

差异：

- DMS 是单材料 + 即时生成 + 冷却；
- 我们是多材料 + `workDone / manufactureWork` 制造进度；
- DMS 平台毁掉已部署单位；
- 我们改为内部河姆渡掉到附近。

### 19.6 停靠入库

#### 19.6.1 停靠格

固定使用基站的 `InteractionCell`。

- 如果停靠格没有轨道：
  - 基站仍可作为制造 / 存放 / 充电 / 维修设施；
  - 不能部署 / 入库；
  - 基站窗口显示“停靠格没有轨道”。

#### 19.6.2 入库流程

没有“召回”按钮。河姆渡沿玩家轨道走到归属基站的 `InteractionCell` 后：

1. 如果手里还抱着货物：
   - 先掉在停靠格；
2. `Pawn.DeSpawn()`；
3. 存入基站内部 holder；
4. 清除河姆渡在地图上的活动状态；
5. 基站窗口状态变为“存放中”。

#### 19.6.3 自动入库

归属河姆渡到达停靠格时，默认自动入库。

### 19.7 充电 / 维修 / 自动放出

#### 19.7.1 充电

参考原版 `Building_MechCharger`：

```csharp
need.CurLevel += 0.00083333335f * delta;
```

约等于 50 能量 / 天。

- 基站通电时充电；
- 断电时停止；
- 存放中的河姆渡不 tick，由基站主动充电。

#### 19.7.2 维修

维修**完全免费**，不消耗电量，不消耗材料。

参考原版 `JobDriver_RepairMech` / `MechRepairUtility`：

```csharp
TicksPerHeal = Mathf.RoundToInt(1f / pawn.GetStatValue(StatDefOf.MechRepairSpeed) * 120f);
```

每 `TicksPerHeal`：

```csharp
MechRepairUtility.RepairTick(pawn);
```

维修完成的条件：

```csharp
!MechRepairUtility.CanRepair(pawn)
```

即：

- 没有可治疗的 `Hediff_Injury`；
- 没有 `Hediff_MissingPart`；
- 没有缺失武器。

#### 19.7.3 自动放出

当存放中的河姆渡满足：

1. 完全修复；
2. 电量 >= 基站设置的阈值；

基站自动把它部署回停靠格。

- 默认阈值：80%；
- 阈值在基站窗口中可调；
- 默认开启自动放出；
- 如果停靠格没有轨道 / 被占用，则等待并显示原因。

部署时：

- 生成在停靠格；
- 设置初始朝向为停靠格上轨道方向；
- 恢复 `CompRailRider.hasLastDirection`；
- 河姆渡重新进入轨道。

### 19.8 UI

#### 19.8.1 基站建筑 gizmo

- `基站管理`：打开 `Dialog_RailBaseStation`。

#### 19.8.2 `Dialog_RailBaseStation`

分四块：

1. **基站状态**
   - 容量：`x/2`
   - 电力
   - 制造状态
2. **归属河姆渡列表**
   - 名称
   - 编号
   - 状态：已部署 / 存放中 / 制造中
   - 电量 / HP
   - 操作：部署 / 入库（仅停靠格上时可用）
3. **制造面板**
   - 所需材料：75 Tungsteel + 1 ComponentIndustrial
   - 当前库存
   - 开始 / 取消制造
   - 进度条
4. **自动维护设置**
   - 电量阈值
   - 自动放出开关
   - 关闭按钮

#### 19.8.3 河姆渡 gizmo

- `设置归属基站`；
- 不再有召回 / 取消召回。

#### 19.8.4 全局控制中心

保留为可选总览：

- 可显示所有基站；
- 可显示所有河姆渡及其归属；
- 不作为唯一入口。

### 19.9 贴图

先复制 DMS 的：

```text
Textures/Things/Building/Drone_Platform.png
Textures/Things/Building/Drone_Platform_Pan.png
```

到 DMSNF：

```text
Textures/Things/Building/RailBaseStation/BaseStation.png
Textures/Things/Building/RailBaseStation/BaseStation_Pan.png
```

作为占位。后续再替换为河姆渡专用基站贴图。

### 19.10 实现拆分建议

#### 阶段 1：基站基础

- `DMSNF_RailBaseStation` 建筑；
- `CompProperties_RailBaseStation` / `Comp_RailBaseStation`；
- 容量 2；
- 归属管理；
- 停靠入库；
- 基站被毁时内容物掉附近。

#### 阶段 2：充电 / 免费维修 / 自动放出

- 充电速率参考 Biotech；
- 维修免费，参考 `MechRepairUtility`；
- 完全修复 + 电量阈值后自动部署。

#### 阶段 3：制造

- 输入材料容器；
- 75 Tungsteel + 1 ComponentIndustrial；
- 10000 tick / 250W；
- `DMS_UAVBasis` 研究前置；
- 完成后生成新河姆渡并自动归属。

#### 阶段 4：UI 与贴图

- `Dialog_RailBaseStation`；
- 河姆渡归属 FloatMenu；
- DMS Drone Platform 占位贴图；
- 多基站同网络。

### 19.11 红线

- 不改变 `RailCommand` 存档格式；
- 不引入 JobGiver / ThinkTree / 通用 AI 寻路；
- 不做自动返航；
- 不做全图召回；
- 归属不影响轨道行进；
- 源码与 DLL 同提交。

### 19.12 实现落地记录

> 状态：代码 / 配置 / 单测已落地，待游戏内实测。

已按 §19.10 阶段 1–4 完成基站第一版实现，关键落地选择如下：

- **基站可旋转**：`DMSNF_RailBaseStation` 使用 `rotatable=true`，`InteractionCell` 偏移为 `(0,0,1)`，玩家旋转基站即可决定停靠格朝向。
- **归属不新增 comp、不碰 WIP XML**：`HomeStation` 存在现有 `CompRailUnitId` 的 `Building` 引用上；归属只影响停靠、存放、充电、维修与容量，不影响轨道行进。
- **容量 2**：占用 = 已部署归属 + 存放中 + 制造占位；制造开始时预占。
- **停靠入库**：`Comp_RailRider.CompTick` 在无任务、未移动时调用 `CompRailUnitId.TryAutoDock`；到达 `InteractionCell` 且归属正确则自动入库，入库前先丢下手里的货。
- **充电 / 维修 / 自动放出**：基站每 60 tick 处理一次；充电按 50 能量/天，维修免费，完全修好且电量达到阈值后自动放出；默认阈值 80%、自动放出默认开。
- **制造**：`75 Tungsteel + 1 ComponentIndustrial`、`10000 tick`、`250W`；`DMS_UAVBasis` 前置；完成后生成新河姆渡并存入基站。
- **材料进站**：没有新增建筑类或 JobGiver；基站通过 `CompFloatMenuOptions` 让原版殖民者搬运配方材料。
- **基站被毁**：输入材料与存放中的河姆渡掉在附近；存放/已部署河姆渡清除归属并通知玩家；制造中途被毁会退还已扣材料。
- **UI**：新增 `Dialog_RailBaseStation`；`Dialog_RailControlHub` 增加“基站”区块；占位贴图复制自 DMS Drone Platform。

新增 / 修改文件：

- `Source/DMSNF/RailAutomation/Comp_RailBaseStation.cs`
- `Source/DMSNF/RailAutomation/RailBaseStationMath.cs`
- `Source/DMSNF/RailAutomation/Dialog_RailBaseStation.cs`
- `Source/DMSNF/RailAutomation/Comp_RailUnitId.cs`
- `Source/DMSNF/RailAutomation/Comp_RailRider.cs`
- `Source/DMSNF/RailAutomation/Dialog_RailControlHub.cs`
- `1.7/Defs/Things_buildings/DMSNF_RailBaseStation.xml`
- `1.7/Languages/English/DefInjected/ThingDef/DMSNF_RailBaseStation.xml`
- `1.7/Languages/ChineseSimplified/Keyed/DMSNF_General.xml`
- `1.7/Languages/English/Keyed/DMSNF_General.xml`
- `Textures/Things/Building/RailBaseStation/BaseStation.png`
- `Textures/Things/Building/RailBaseStation/BaseStation_Pan.png`
- `Source/DMSNF.Tests/RailBaseStationMathTests.cs`
- `Source/DMSNF.Tests/DMSNF.Tests.csproj`

验证结果：

- Release 构建 0 警告 / 0 错误；
- 单元测试全仓 89 个（2026-12 统计口径；其中轨道相关 4 个测试文件共 28 个）；
- `python tools/validate_config.py` 全绿；
- `Assemblies/DMSNF.dll` 已按最终源码重建并通过制品一致性校验；
- 尚未游戏内实测。

游戏内最小验证线：

1. 旋转基站，使 `InteractionCell` 对着一格轨道；
2. 用基站 FloatMenu 装填 `75 Tungsteel + 1 ComponentIndustrial`；
3. 开始制造，断电应暂停、通电继续，读档后继续；
4. 完成后新河姆渡应出现在基站存放中，并自动充电 / 维修；
5. 修好且电量达到阈值后自动部署到停靠格，沿轨道方向继续走；
6. 让一台低电 / 受伤的归属河姆渡沿轨道走到停靠格，确认自动入库、手里货物掉落；
7. 通过河姆渡 gizmo 设置 / 取消归属，并确认容量 `2/2` 时无法再指定第三台；
8. 保存 / 读档，确认归属、存放、制造进度都恢复；
9. 拆除基站，确认输入材料与存放河姆渡掉落，已部署归属被清除并收到通知；
10. 同一条轨道网络上放两台基站，确认停机与管理互不干扰。

### 19.13 修复与演示更新

针对基站实机暴露的问题做了以下修正，并更新了 Dev 演示：

- **基站停靠格随旋转改变**：`DMSNF_RailBaseStation` 补 `<hasInteractionCell>true</hasInteractionCell>`。
  此前只有 `interactionCellOffset` 而没有 `hasInteractionCell`，RimWorld 会退化成固定顺序的相邻格选择，
  所以表现为“永远北向”。
- **部署后不再立刻回库**：`CompRailRider.NotifyDeployed` 增加“离开部署格前禁止自动入库”的 latch，
  并随 `PostExposeData` 持久化；手动入库按钮不受该 latch 限制。
- **制造材料 XML 改为正确格式**：`manufactureCost` 由错误的
  `<li><thingDef>…</thingDef><count>…</count></li>` 改为
  `<Tungsteel>75</Tungsteel><ComponentIndustrial>1</ComponentIndustrial>`。
  此前 `ThingDefCountClass.LoadDataFromXmlCustom` 实际读不到 `thingDef`，导致 UI 不显示材料、`HasIngredients` 误判为无成本。
- **空/无效材料配置防御**：`HasValidManufactureCost` 会拒绝空列表或 `thingDef`/`count` 无效的条目；
  此类基站禁止制造，并在 spawn 时 `Log.ErrorOnce`；窗口显示“制造材料配置无效”。
- **装料提示**：基站窗口制造面板显示输入仓 `已存 / 上限`，并提示“选择一名殖民者，右键点击基站，选择装填材料”。
- **Dev 演示更新**：
  - 旧 (8,0) `DMSNF_RailStation_Charge` 已从演示移除，替换为普通方向轨道；
  - (8,-1) 放入北向 `DMSNF_RailBaseStation`，停靠格 = (8,0)；
  - 现有河姆渡设为该基站归属；
  - 基站输入仓预装 `75 Tungsteel + 1 ComponentIndustrial`；
  - 基站增加 DEV gizmo：填满材料、制造进度 +2500、立即完成制造、清空输入、强制放出存放单位。
- **充电节点范围**：`DMSNF_RailStation_Charge` 只从 Dev 演示移除，正常游戏中仍然保留，可继续研究和建造。

待实机验证：

1. 旋转基站，确认停靠格高亮、入库判定和部署格跟着转。
2. 从基站放出一台河姆渡，确认它会先离开 (8,0)，不会下一 tick 被立刻收回。
3. 无料时开始制造按钮禁用并给出原因；右键基站可看到搬运材料选项。
4. 装料后开始制造，断电暂停、通电继续，读档后继续。
5. 基站的 DEV gizmo 各按钮可按预期工作。
6. 保存 / 读档后，归属、存放、制造进度和部署 latch 都恢复。

### 19.14 按需自动入库（方案 A）

状态：已实现，未改演示线路，待实机验证。

为避免河姆渡满电满血也每圈进站、反复 `DeSpawn` / `Spawn`，基站自动入库改为“仅在需要维修或补电时入库”：

- 基站新增持久化设置：
  - `autoDockOnlyWhenNeeded`：默认 true；
  - `autoDockEnergyThreshold`：默认 0.7（70%）。
- 自动入库判定：
  - 仍必须满足停靠格有轨道、河姆渡无任务且未移动、归属正确等基础条件；
  - `autoDockOnlyWhenNeeded == false`：保持旧行为，到停靠格就入库；
  - `autoDockOnlyWhenNeeded == true`：
    - `MechRepairUtility.CanRepair(pawn)` 为真（需要维修），或
    - `Need_MechEnergy.CurLevelPercentage < 0.7`（需要补电）
    - 才自动入库；
  - 自动放出关闭时，按需自动入库同步禁用，避免收进去后无法自动放出。
- 手动“入库”按钮不受上述限制，仍可强制收回。
- 基站窗口“自动维护设置”新增：
  - “仅需维护时自动入库”开关；
  - “自动入库电量阈值”调节。
- Dev 演示线路不变；基站 DEV gizmo 增加“让归属河姆渡低电”，用于直接测试自动入库 → 充电 → 自动放出。
- 新增纯逻辑单测 `RailBaseStationMath.ShouldAutoDock`，覆盖“按需 / 全量”、“自动放出关闭”等分支。

默认行为变化：

- 新基站默认“仅需维护时自动入库”。
- 旧存档若因缺失字段读入，会落到默认 true / 70%；该兼容路径仅为历史实现，当前开发期不作为验收要求。
- 该方案不改变 `RailCommand` 存档格式，不引入 JobGiver / ThinkTree / 通用寻路，也不做召回。

## 20. 轨道/基站收口

> 状态：已实现；基站 v1 的基础实现已落地，本节只记录收口内容。

收口阶段不做新玩法，只处理已验收的轨道/基站功能。

### 20.1 RA-008：轨道网格投影生命周期助手

- 新增 `Comp_RailGridProjector` 抽象基类，统一：
  - `PostSpawnSetup` → `ProjectToGrid`
  - `PostDeSpawn` → `ClearFromGrid`
  - `PreSwapMap` / `PostSwapMap`
- `Comp_RailCommandSource` / `Comp_RailChargeNode` / `Comp_RailBranch` 改为继承该基类，只实现：
  - `ProjectToGrid`
  - `ClearFromGrid`
- 行为不变；写入 / 擦除仍走各 Comp 原有的 `WriteCommand` / `WriteAux` 逻辑。

### 20.2 RA-011：StandTicks 设计常量

- `JobDriver_OperateAutonomousBench.StandTicks = 240` 保持常量。
- 语义：只决定河姆渡开动后陪台子“演”多久（约 4 秒），不参与配方工作量、不参与存档。
- 代码注释已补充；§8.2 与 §12.2 已同步。

### 20.3 RA-012：静态缓存假设

- `CompRailRider.PowerCell`：
  - 明确缓存假设为“mech def 在 spawn 时一次性挂载，运行中不增删 comp”；
  - 如未来支持运行时增删，必须重置 `powerCellResolved`。
- `MapComponent_RailCommands.railDefs`：
  - 明确只依赖启动/Def 加载后固定的 ThingDef 列表；
  - 如未来支持运行时注入或移除 ThingDef，必须清空 `railDefs` 并重扫。

### 20.4 RA-006：Fortified / 原版反射兼容自检

- `FortifiedBenchUtility.ValidateReflection(out error)` 检查：
  - `Fortified.Building_WorkTableAutonomous.TickInterval` 委托是否绑定；
  - `Fortified.Building_WorkTableAutonomous.PlayEffecter` 是否存在；
  - `WorkGiver_DoBill.TryFindBestBillIngredientsInSet` 是否可解析。
- 开发者菜单新增：
  - `DMSNF: 轨道反射自检`
- 升级 Fortified / RimWorld 后，先跑这条自检；失败会明确报错，不会静默退化。

### 20.5 RB 待办

基站后续任务已记入 [TODO_RailAutomation.md](TODO_RailAutomation.md)：

- `RB-001` 基站 / 轨道专用 gizmo 图标与正式贴图 — 等美术。
- ✅ `RB-002` 基站诊断与全局总览 — 已实现：诊断窗口增加基站检查项；控制中心显示基站容量 / 电力 / 制造状态，河姆渡条目显示归属。
- `RB-003` 基站数值与制造平衡实测。
- `RB-004` 多基站 / 归属 / 跨档回归。
- `RB-005` 基站 v2 / 轨道物流进阶 — 已选方向 C，收口完成后启动。

### 20.6 收口后仍搁置

- `RA-003`：等真实崩溃堆栈。
- `RA-005`：等美术资源。
- `RA-007`：建设预览 / L 形拖拽，优先级低于收口。
- 线路编辑器 / ASF 软适配：进入 C 方向设计阶段后再拆。

## 21. 基站 v2：输入仓硬过滤

> 状态：代码已实现；待实机验证。
> 制造队列方案已评审撤回：基站制造是低频操作，排队、预留、队列按钮和对应文案都显得多余。

### 21.1 输入仓硬过滤

- 新增 `RailBaseStationInputOwner : ThingOwner<Thing>`。
- 只允许当前 `manufactureCost` 中的材料进入。
- 旧存档迁移（已实现的历史兼容逻辑，不再作为新功能要求）：
  - 旧输入仓中的配方材料保留；
  - 非配方旧物在基站 spawn 时掉到基站附近，不静默删除。
- 输入仓仍然是 `IThingHolder`，右键原版搬运路径保持不变。

### 21.2 制造简化

- 基站制造恢复单炉模式：
  - 材料够、通电、有空位 → 开始制造；
  - 造完 → 生成并存放在基站；
  - 需要继续时，再点一次“开始制造”。
- 不保留排队、取消排队、清空队列、队列上限、材料预留等状态与 UI。

### 21.3 文案整理

- 删除了队列相关文案。
- 制造面板恢复为“材料 / 进度 / 开始制造 / 取消制造”。
- 部分基站文案改为更短的操作导向写法，例如：
  - `搬运材料：选中殖民者右键基站。库存 {0}/{1}`
  - `维护时自动入库`
  - `放出电量`
  - `入库电量`

## 22. 基站 v2 / 轨道物流进阶：C2 装货过滤与卸货优先级

> 状态：代码已实现；待实机验证。

### 22.1 装货站过滤（RB-009）

- 新增 `CompRailLoadFilter`，挂在 `DMSNF_RailStation_Load` 上。
- 默认 `filterEnabled = false`，保持旧行为 = 照单全收。
- 开启后：
  - `CompRailFreight.TryPickup` 只捡通过 `ThingFilter` 的物品；
  - 过滤只作用于装货站本格；河姆渡仍然只扫本格 + 四邻。
- UI：
  - 装货站 gizmo：`配置装货过滤`；
  - 窗口沿用原版 `ThingFilterUI`，上方增加启用/关闭开关；
  - 检视面板显示过滤开启状态与允许种类数。
- 诊断：
  - 如果过滤开启但白名单为空，`Dialog_RailDiagnostics` 会提示。

### 22.2 卸货目标优先级（RB-010）

- `CompFeedContainer` 新增持久化：
  - `unloadPriority` 默认 `0`。
- `CompRailFreight.TryDeliver` 改为：
  1. 先收集四邻中当前货物可接收的收料仓；
  2. 过滤掉 `SpaceLeftFor <= 0` 的；
  3. 按 `unloadPriority` 降序排序；
  4. 同优先级用 `thingIDNumber` 作为稳定次序；
  5. 依次尝试转移。
- UI：
  - `Dialog_FeedFilter` 增加 `卸货优先级` 行，可用 ± 步进调整；
  - 检视面板显示当前优先级。
- 限制：
  - 只影响卸货目标选择，不改变收料仓白名单；
  - 不改变收料仓白名单语义；
  - 现在支持一个工作台绑定多个收料仓，也支持一个收料仓绑定多个工作台；配料从所有绑定仓聚合挑选。

### 22.3 Dev 演示

- 装货站开启过滤，只允许本线路的 `ChunkSandstone`。
- 卸货站旁放两个收料仓：
  - 主仓：绑定切石桌，优先级 `10`；
  - 备用仓：不绑定，优先级 `0`。
- 预期表现：
  - 装货站只捡砂岩块；
  - 主仓可接收时优先进主仓；
  - 主仓满后河姆渡才往备用仓卸。

### 22.4 待实机验证

1. 装货过滤默认关闭时行为与旧版一致。
2. 开启后非白名单物品不被捡起。
3. 诊断窗口能提示“过滤开启但白名单为空”。
4. 两个收料仓并存时，优先级高的先被填满。
5. 主仓满后，河姆渡转向备用仓；备用仓过滤不满足时继续携带并报告原因。
6. 存档 / 读档后，装货过滤、优先级都恢复。

### 22.5 多仓聚合供料（修复）

- `CompFeedContainer` 的绑定关系从单一 `Thing` 改为 `List<Thing>`；一个收料仓可绑多台工作台。
- `MapComponent_RailCommands` 的反查表从“工作台 → 单个仓”改为“工作台 → 仓列表”。
- `CompFeedContainer.FindAllFor(workbench)` 返回全部绑定仓；`Comp_RailWorker` 的配料池由所有绑定仓的库存合并而成。
- 普通台 Job 不再依赖单一 `TargetIndex.C`：`JobDriver_DoStagedBill` 直接按每件配料的 `ParentHolder` / 主动取出记录检查是否还在位。
- 普通台完成一单后调用 `CompRailWorker.NotifyKickOffFinished`，先让轨道把机械体带走，避免它在同一格连续接单、永远到不了串联在后面的台子。
- 基站装料 float menu 文案对齐 DMS 控制平台的“装填”。
- 读档时反查表重建改到 `PostMapInit`（F10.2）：建筑按 `def.size.Magnitude` 顺序 spawn，收料仓不能先于工作台时把尚未 spawn 的有效绑定剪掉。
- 普通台收尾包装原版 `finish.initAction`，临时 `DropOnFloor` 并 `finally` 还原 `storeMode` / `storeGroup`；`Comp_RailWorker` 过滤 `Bill_Mech`（F10.1）。


## 23. 轨道物流总览与诊断（C3）

> 状态：代码已实现；待实机验证。

### 23.1 控制中心

`Dialog_RailControlHub` 新增 / 增强：

- 新装货站区块：
  - 显示装货过滤开 / 关与允许种类数；
  - 点击打开装货过滤窗口。
- 收料仓条目：
  - 显示已存 / 上限；
  - 显示卸货优先级；
  - 显示绑定工作台。
- 河姆渡条目：
  - 显示编号；
  - 显示归属基站；
  - 显示当前携带物。

### 23.2 线路体检

`Dialog_RailDiagnostics` 新增：

- 装货过滤开启但白名单为空；
- 卸货站相邻多个收料仓优先级相同，提示设置主备；
- 基站相关检查沿用 RB-002。

### 23.3 待实机验证

1. 控制中心能列出装货站、收料仓、基站、河姆渡。
2. 装货站显示过滤状态；点击能打开过滤窗口。
3. 收料仓显示优先级与绑定台子。
4. 河姆渡显示携带物与归属。
5. 体检能提示“过滤开启但白名单为空”。
6. 两个相邻收料仓优先级相同时，体检能提示。

---

> 维护约定：本文只记录当前设计与未决风险；实现过程、历史评审与已撤回方案进入 `archive/` 与 `CHANGELOG.md`。
