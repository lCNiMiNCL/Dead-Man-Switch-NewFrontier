# 轨道自动化系统（设计与实现）

> **历史归档**：本文是设计初衷与使用说明的历史版本，非当前实现依据。归档日期：2026-12-17。
> 当前主文档见 [`RailAutomation.md`](../RailAutomation.md)；代码审查历史见 [`RailAutomation_CodeReview.md`](RailAutomation_CodeReview.md)。

> 状态：功能完整（在 `Source/DMSNF/RailAutomation/`，20 个源文件，历史计数）。界面已改造两扇窗口（道岔配置、收料仓过滤），见 §11。
> 本文件记录"为什么这么做"和"怎么用"；具体实现细节以代码注释为准（注释写得很密）。
> 涉及模块：新系统本身 + 与 `Retrofit`（自动化改装）的对接。基线版本 0.3.1 / RimWorld 1.6（历史）；2026-10-18 已同步当前仓库的 1.7 路径。

---

## 1. 一句话

一台**没有 AI 的工业机械体（河姆渡）**沿轨道被推着走，行为完全由"地板/节点的指令"决定：
装货站捡货 → 轨道 → 卸货站把货倒进收料仓 → 干活地板停下来做单 / 开动半自动台 / 岔路分流，电量不够就在充电节点停下补电。

设计上刻意**不走原版机械体那套**：思考树是空树（没有任何 JobGiver），机械师体系（主体 comp、带宽、管控/失控）被剥掉。
代价是要自己补几处原版兼容（见 §6），好处是行为完全可预测、可验证。

---

## 2. 机械体：河姆渡

- 定义：`1.7/Defs/Things_race/DMSNF_RailMech.xml`，`defName` 仍是 **`DMSNF_Mech_RailDrone`**（只有游戏内名改成了"河姆渡"，中英 label 分别在 def 与 `DefInjected`）。
- 继承 `LightMechanoid`，重写 `comps Inherit="False"`：**剔除 `CompProperties_OverseerSubject`**（否则会有机械师管控/带宽/失控），保留 `CompAttachBase` / `CompMechanoid` / `WakeUpDormant` / `MechRepairable`，再加本系统的 5 个 comp：
  `RailFreight`（装卸）、`RailWorker`（干活/派单）、`RailPowerCell`（电力）、`RailRider`（走路）、`RailUnitId`（编号）。
- 电量：**沿用原版值**（`MechEnergyUsageFactor` 1 ≈ 10 能量/天、`MechEnergyLossPerHP` 0.66），靠"充电节点"补电。
- 技能：`<mechFixedSkillLevel>20</mechFixedSkillLevel>`（原版默认 10；这个数字同时决定产品品质，见 §6.4）。
- 不充电、不战斗、不巡逻、不自己找工作；玩家手动指令优先（有 curJob 时轨道让位）。

---

## 3. 指令模型（`RailCommand.cs`，纯逻辑，被单测链接）

**两层结构**，都在 `MapComponent_RailCommands` 里：

| 层 | 粒度 | 内容 |
|---|---|---|
| 主层 | 一格 **1 byte** | bit0-1 方向 / bit2 沿用进入方向 / bit3 装货 / bit4 卸货 / bit5 干活 / bit6 附加层 / bit7 有效位 |
| 附加层 | 一格 **1 int** | bit0-8 道岔三出口（每槽 3 bit：**0=空、1-4=北东南西**）／ bit9-10 节点种类（None / Branch / Charge） |

- **为什么两层**：主层 8 位已经排满，塞不下三个方向；且"附加层标志"能让机械体先做一次数组索引就知道要不要再读一层。
- **位序就是存档格式**：`RailCommandTests` / `RailBranchTests` / `RailAuxNodeTests` 把字节位序、出口打包、"空=0"都钉住了。
- 读取入口 `RailGrid.TryGetCommand` / `TryGetAux`（每次就是一次数组索引，调用频率是"每踏入一格一次"）。

---

## 4. 建筑与站点

| def | 说明 |
|---|---|
| `DMSNF_RailTrack` | 可旋转的四向轨道；朝向 = 推进方向 |
| `DMSNF_RailStation_Load` | 装货站：手空时捡本格 + 四邻格的散落物 |
| `DMSNF_RailStation_Unload` | 卸货站：把手上的货倒进相邻收料仓（遵守其进料过滤） |
| `DMSNF_RailStation_Work` | 干活地板：看相邻工作台有没有活 → 派单（见 §5） |
| `DMSNF_RailStation_Charge` | 充电节点：电量不满就停下补电，充满自动继续走（速率写在建筑上，默认 50/天） |
| `DMSNF_RailSwitch_Energy/_Item/_UnitId` | 三种道岔：判据分别是**电量 / 手持货物清单 / 机体编号**，判据输出 0/1/2 对应三个出口方向，**出口留空 = 按进入方向直行** |
| `DMSNF_FeedContainer` | 收料仓：带进料白名单与每种上限的缓冲；可绑定半径内多台工作台，也可由多个仓共同给一台工作台供料 |

- 站点都不可旋转（不定义方向，沿用进入方向）；建筑只负责"生成时写指令、销毁时擦指令"（`CompRailCommandSource` / `CompRailBranch` / `CompRailChargeNode`）。
- 贴图目前全是**占位**（原版地形贴图染色、小货架多向图）。

---

## 5. 两条派单路径（干活地板 `CompRailWorker`）

只在"刚踏入一格"或"刚干完一票"时看活，不做周期扫描。相邻扫描只认**自身格 + 上下左右四格**（斜角不算）。

1. **普通工作台（原版/多数 mod，以及未进自动化名单的普通台）** → `JobDriver_DoStagedBill`：
   配料**只从绑定收料仓取**（记账成 `job.placedThings`，不搬运、不落地），尾部复用原版 recipe toil（造未完成品 / 干活 / 收尾）。
2. **Fortified 半自动台**（`Fortified.Building_WorkTableAutonomous`）→ `JobDriver_OperateAutonomousBench`：
   把料从收料仓转进台子（走它自己的 `Notify_HauledTo` 入料口）→ 调 `StartBill` 开动 → **站几秒"演"一下** → 段末调 `Finish`。
   台子的账本是它自己的（`activeBill` / `curWorkAmount` / `prepared`），而且 **`TickInterval` 要有人推**（Fortified 的 `Tick` 没调 `base.Tick()`）。
   - **DMS 原生 Fortified 设施**（不在 `AutomatableWorkbenchSettings` 名单内）：由河姆渡替它推 `TickInterval` / `PlayEffecter`。
   - **被 XML 静态转成 Fortified 的可自动化工作台**（`TableMachining` / `FabricationBench` + 两个第三方台）：
     **必须先安装「自动化改装」**；没装时河姆渡直接拒绝派单（`DMSNF_RailWorker_NeedAutomation`），
     不会替它推工作量，也不会产出。
   - **已有 `activeBill`**：不再要求收料仓或新配料。`!prepared` 时任何河姆渡都可以接手 `Finish`；
     DMS 原生设施 `prepared` 时由河姆渡替它推 `TickInterval`。

配套规则：

- **让路**：台上正跑着别人的一单 → 跳过；已经在自己跑 → 跳过。
- **没绑收料仓**：直接拒绝并给出原因；不再退回 Fortified 的搬运工单（机械体锁在轨道上，搬运任务必然卡死）。
- **开动完就前进**：驱动收工时通知干活地板"本格别再找活"，否则 `jobJustEnded` 会在原地再派一次单 → 表现为机械体**反复"站立中"**。
- **普通台收尾不创建搬运 Job**：原版 `FinishRecipeAndStartStoringProduct` 在非 `DropOnFloor` 且找到储存格时会 `StartJob(HaulToCell)`，把机械体带离轨道。`JobDriver_DoStagedBill` 现在临时把账单改成 `DropOnFloor`，并在 `finally` 中还原 `storeMode` / `storeGroup`；产物掉在交互格，再由轨道把机械体带走。
- **`Bill_Mech` 不进普通台路线**：机械孕育账单虽然继承 `Bill_Production`，但产物/收尾路径不同，派单侧显式过滤。

- **派单前置检查**：`pawn.CanReserve(bench)`（原版工作流程的顺序）。直接 `StartJob` 会让驱动者的 `TryMakePreToilReservations` 失败：原版打红字 `TryMakePreToilReservations() returned false ... This should have been checked before.`，任务还会带半个状态跑（`curToil = -1`）。
- **退避保险**：同一台台子在 2 秒内被再次派单 → 判定"任务起来就死"，跳过它 10 秒并给出理由。

---

## 6. 兼容补丁（`HarmonyPatches_RailCompatibility.cs`）

全部只对"带 `CompRailRider` 的机械体"生效，且先做最便宜的判断（如 `RaceProps.IsMechanoid`）再找组件。

1. **未完成品创建者的 `workSettings` 为 null**：机械族没有工作设置，读 `Bill_ProductionWithUft.BoundWorker` 会 NRE（连工作台清单页都打不开）。
2. **"仅限机械体"台账放行**（`Bill.PawnAllowedToStartAnew`）。
3. **补挂电量需求**：原版 `MechEnergy` 这个 NeedDef 带 `<playerMechsOnly>`，判定要求 `pawn.OverseerSubject != null`——我们剥掉了主体 ⇒ 需求**压根不会挂上**（症状："怎么调都还是没有电力需求"）。
4. **技能要求**：原版对机械体要求"被机械师控着 + 工作类型表里有这一项"；我们改成按 `mechFixedSkillLevel`（20）判定。注意这个数字**同时决定产品品质**（`QualityUtility` 对机械体直接取它当技能等级）。

---

## 7. 与「自动化改装」（Retrofit 模块）的关系

- 「自动化改装」的承诺是"**使工作台支持自动任务处理**"（自己跑单），但改装挂的是 comp、**改不了 Thing 的类**。
  Retrofit 的 XML 补丁因此把 `TableMachining`、`FabricationBench` 及两个第三方台的 `thingClass` **静态**改成
  `Fortified.Building_WorkTableAutonomous`；真正的门禁是运行期的 `CompRetrofittable` →
  `AutomatableBenches` → `DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill`。
- **类 == Fortified ≠ 已自动化**：没装改装时，这些台子只是"被静态转成了 Fortified 类"，`AutomatableBenches`
  里没有它们，Fortified 的自动 tick 也不会跑；河姆渡必须查 `HasAutomationRetrofit`，不能只查类。
- 装了自动化改装后：Retrofit 的 Tick 补丁只对 `AutomatableBenches`（可自动化改装名单）生效，台子自己按 tick 扣工作量；
  河姆渡只负责投料 + `StartBill` + 陪几秒（**绝不能双推** TickInterval，会双倍扣量/翻倍产出）。
- DMS 原生 Fortified 设施（烧结炉、ICS、洁净台、生化反应器）不在 `AutomatableWorkbenchSettings` 名单内，
  它们没有自动化改装门禁，河姆渡按操作员路线替它们推 `TickInterval`。

---

## 8. 数据放哪、怎么存（`MapComponent_RailCommands`）

- 主层 + 附加层都是**稀疏存盘**（只记非零格的两张 int 表），运行期是 `byte[]` / `int[]`，读档后第一次用到时回填。
- **对照地图校验**（地图加载时一趟）：清掉没有建筑支撑的孤儿格。
  - 组件本次才注入时，`MapInject` 直接调用 `RebuildRuntimeCaches()`，按当前 Thing 列表重建主层 + 附加层；
  - 组件已存在时走 `ValidateAgainstMap()`；若发现“有轨道建筑但主层全空”，也会兜底转重建；
  - **重算不出来的数据（道岔三个出口，玩家配的）在 comp 上有权威副本**，重建时由 comp 重新投影回网格。
- **工作台 → 收料仓反查表**：在 `MapComponent_RailCommands` 里维护（派生数据、不存盘）；正常生成时由 `PostSpawnSetup` 登记，读档时延迟到 `PostMapInit` 统一清理并重建（避免建筑按尺寸顺序 spawn 时误删尚未 spawn 的工作台），`BindTo` / `PostDeSpawn` 实时增删。`CompFeedContainer.FindAllFor` 先查表（O(1)），未命中才扫一遍建筑并把结果记进表（自愈）；反查表现在返回一个工作台绑定的所有收料仓。

---

## 9. 踩过的坑（别再踩）

- **稀疏存盘里 0 = "这格没数据"** ⇒ 打包编码必须让"空"是 0（道岔出口最初写成"0=北"，结果"出口0=北、其余留空"正好打包成 0，被静默丢掉）。
- **缺省位序就是存档格式**：改动要同步 `*Tests`。
- **容器里的物品 `Spawned == false`**：原版很多分支只处理"地上的物品"（造未完成品时配料会重复存档 ⇒ 已有全局补丁）。
- **读档时不要在 `PostSpawnSetup` 清理“尚未 spawn 的工作台”**：RimWorld 读档时建筑按 `def.size.Magnitude` 从小到大 spawn，`1x1` 收料仓可能先于 `3x1` 工作台；此时 `!bench.Spawned` 会把有效绑定误判为失效并永久解绑。绑定反查表应在 `PostMapInit`、即全部建筑 spawn 完成后重建。

- **复用原版 recipe toil**：驱动者必须继承 `JobDriver_DoBill`（`Toils_Recipe` 有 4 处硬转换），`job.targetB` 要指向最后一件配料。
- **直接 StartJob 而不先 CanReserve** → 原版红字 + 坏任务（见 §5）。
- **XML 里的枚举值写错**只有进游戏读 def 才炸（`ParseHelper.FromString` 抛异常、整个 def 加载失败）⇒ `tools/validate_config.py` 已加第 6 项检查。
- **机械族没有 `skills`**（原版只给 Humanlike 建）⇒ 技能要求只能靠 `mechFixedSkillLevel` + 我们那条补丁。
- **Fortified 自动台**：`StartBill` 是启动开关；`TickInterval` / `PlayEffecter` 是 protected，要反射拿（`FortifiedBenchOperator` 里缓存了委托）。
- **标签/文案**：新增 Keyed 键必须中英同步（`validate_config.py` 校验键集一致）。

---

## 10. 门禁

```powershell
dotnet build Source/DMSNF/DMSNF.csproj -c Release     # Release 0 警告（TreatWarningsAsErrors）
python tools/validate_config.py                       # XML/DefOf/键集/DefInjected/枚举值
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj     # 纯逻辑单测（历史：51 个）
dotnet format Source/DMSNF.Tests/DMSNF.Tests.csproj --verify-no-changes
```

测试工程**只链接不引用 Verse/Unity 的纯逻辑源码**：现在链接的是 `RailAutomation/RailCommand.cs`（里面是朝向枚举、指令字节、附加层、道岔出口、判据映射——原来分散在 5 个文件里）。想让新逻辑进单测，就得切成不依赖 Verse 的纯函数。

---

## 11. 界面（UI）

轨道系统的窗口**不自建配色**：一律用 `ColonialOfficeUIUtility`（`DMSNF.ColonialOffice`，`internal static`，同程序集加个 `using` 就能用）。
理由写在 [ColonialOffice.md](../ColonialOffice.md) §2.5.2——那套暖调暗色 v2.1 是本仓库的**唯一规范色板**，明确要求"代码里不得自造别名、无双主题"。
窗口形态照 `Dialog_DMSColonialOfficeColonyScope`（107 行）：普通原版 `Window`，**不设** `doWindowBackground = false`、不写自定义窗框，
就在里面用调色板画文字与控件。

### 11.1 判据输出号（0 / 1 / 2）不上界面

`0 / 1 / 2` 是**指令协议与存档格式里的内部编号**（§3、§4），是给写代码和排查用的，**玩家不需要认它**。
所以界面上一律按**语义**表达，行标直接用 `OutputHint(index)`（"电量低于设定值" / "清单内" / "编号更小"），
检视面板同样按语义列（`DMSNF_RailSwitch_Inspect` 现在收 7 个参数）。

> 新增键时注意：`DMSNF_RailSwitch_Output`（"输出 {0}"）已因此删除。别再把它加回来。

### 11.2 ± 步进：照抄既有约定

步长实现在 `RailInfrastructure.RailStepUtility.DeltaFromModifiers()`：无修饰键 ±1、Shift ±10、Ctrl（macOS 是 Command）±5，
Shift 与 Ctrl 同时按下取较大档（±10），点击那一刻读 `Event.current`。
出处是 [ColonialOffice.md](../ColonialOffice.md) §2.5.4 与 `Page_MaterialAllocation` / `Page_ProcurementContract`——
那两处是页面私有方法，所以这是同一约定的**第二份实现**（约定本身只有一套）。

界面上的形式也是照抄的：`DrawSmallStepButton(rect, "−"|"+", enabled)` + 一个 `Tiny` / `SpecTextTitle` / 居中的读数，
到量程两端就把对应按钮置灰。**输入框仍保留原版 `Widgets.TextFieldNumeric`**——这一套暗色界面还没有样式化输入框
（整个 ColonialOffice 只用过一个原版 `Widgets.Checkbox`），而编号、阈值都需要直接跳到某个值。
目前只有道岔的**电量阈值（0–100）**加了 ±；单种上限（1–100000）量程太大没加（加了反而难用）。

### 11.3 两条硬规矩（都踩过一次）

1. **同一套几何只能算一处。** 窗口高度、列位置这类东西，测量/绘制的每一处调用点都去调同一个方法算，
   别在调用点手写偏移量。踩过两次：①道岔窗口的高度测量漏算了出口行最后一个行距（少 4px，"关闭"按钮被吃掉一点）；
   ②收料仓窗口的表头用 `inner.width`、数据行用 `viewRect.width`（差了滚动条的 20px），表头与整列数据错开。
   现在道岔窗口的唯一来源是 `MeasureContentHeight()`，收料仓的是 `RowColumns(...)` + `ScrollbarWidth`。
2. **窗口高度由内容算出来，不用手数坐标。** 只用 `Text.LineHeightOf(font)`——纯数组查表，不依赖 GUI 上下文、
   也不动全局 `Text.Font`，所以能在 `InitialSize` 里安全地读；**不要用 `Text.CalcHeight`**（那个走 `GUIStyle`）。
   唯一会换行的段落用 `DrawBriefDescription`，它封顶 3 行，按 3 行上限预留即可。

### 11.4 已改造的窗口

| 窗口 | 状态 |
|---|---|
| `Dialog_RailSwitch`（道岔配置） | ✅ 三个出口各一行、行标是语义、右侧 `DrawSegmentedChoice` 五段选方向（北/东/南/西/空，段下标与 `RailDirection` 枚举值天然对齐），三个出口各一个 accent 色（军绿/暖铜/冷青，色板里现成的三档）；电量阈值带 ± |
| `Dialog_FeedFilter`（收料仓进料过滤） | ✅ 标题/提示/表头三列/列表/底栏五段；表头与行共用列几何；空列表用 `DrawChannelEmptyState`；"移除"与"清空"用 `SpecDanger` 危险色 |
| `Dialog_RailUnitId`（机体编号） | ⬜ **未做**（计划第 2 步）：要用 `DrawStatMetricCard` 呈现当前编号并加 −/+ |
| `Dialog_RailSwitchFilter`（道岔货物清单） | ⚠️ 只能换标题。主体是原版 `ThingFilterUI`，不提供换皮入口；要改就得自己重写物品选择器 |

### 11.5 还没做的界面项

- **gizmo 图标**：道岔 / 收料仓 / 机体编号共 5 个按钮的 `icon` 为空。原版 `Command.DrawIcon` 在 `icon == null` 时回退到
  `BaseContent.BadTex`——也就是**洋红色的"贴图缺失"占位**，不是"空按钮"。所以这是可见缺陷，不是"朴素"。
  （全库同类缺陷清单见 §12 备注：轨道系统之外已无同类玩家可见项——原 `FoldableSolarArray` 一处已随 2026-11 清理批次（`NF-6`）删除。）
- **地图内的选中可视化**：站点作用范围、轨道推向哪一格、道岔出口连线——现在只能靠贴图（而贴图是占位）。
  原版钩子是 `ThingComp.PostDrawExtraSelectionOverlays()`，不需要给建筑单独写 `thingClass`。
- **检视面板**：轨道朝向、站点作用格（本格 + 上下左右四格，不含斜角）都还没有。

---

## 12. 未做 / 待定

- **半自动台前"每趟都要站一下"**：DMS 原生 Fortified 设施仍由河姆渡替它推 `TickInterval`（它们不在自动化改装名单内）；可自动化改装名单内的工作台装好改装后由 Retrofit 补 tick，河姆渡只做开动那一趟。
- `CompProperties_RailFreight` 的 `enablePickup` / `enableDelivery` 两个开关从没在任何 XML 里设过（要么在 def 里显式写上，要么删）。
- `RailDebugLog.Log(...)` 的调用点是"先拼串、再判开关"（其中 rider 的"卡住"日志在退避循环里）；没开调试时白分配。
- `Comp_RailCommandSource` / `Comp_RailChargeNode` / `Comp_RailBranch` 三者的"生成时写、销毁时擦、跨图搬移"生命周期几乎一样（各约 15 行），可抽共用助手。
- **全系统贴图是占位**：站点/道岔都是"原版地形贴图染色"，轨道是原版小货架（`drawSize (2,2)` 铺在 1×1 上，会溢出到邻格）。
  界面侧未改贴图（要真美术资源），而是用 §11.5 列出的那些可视化手段补"看不出是什么、往哪走"——那些即便贴图换了也值得留着，
  因为它们表达的是机制（作用范围、出口去向）而不是贴图缺陷。
- 界面侧：道岔的"编号比较值"那一行还没加 ±（只有电量阈值加了），同一个窗口里因此显得不一致；机体编号窗口整个没做（§11.4）。
- 全库同类缺陷（`icon` 为空的 gizmo）：轨道系统之外已无玩家可见项（原 `FoldableSolarArray` 一处已随 2026-11 清理批次（`NF-6`）删除），
  另有 11 处只在 God mode / `Prefs.DevMode` / `ShowDevGizmos` 下出现，属开发者按钮，未动。
