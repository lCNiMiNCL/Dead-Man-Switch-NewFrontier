# TODO - Production

## 内容有：

生产设施和资源建筑这条线：手工冲压机、连续式烧结炉、自动钻井矿机、自动燃料钻井、综合烹调系统等。

> ⬜待办 🔵进行中 🟡待验证 ✅已完成 ⚪已废弃 ｜ 优先级 T0~T3（详见 [总表](../TODO.md)）
>
> 另：文末承接 **RailAutomation（河姆渡）** 模块的关联待办。

## 待验证

- 🟡 `PR-001`（T1）— 生产建筑数值考量与修改，待玩家实测
  - 验收标准：把关键生产建筑的产量、功耗、耗材检查一遍；在近期（26年4月）给出一个测试版小规模测试，听取玩家们的意见，汇总一个平衡改动表。
  - 关联文件：`1.7/Defs/Things_buildings/DMSNF_Production.xml`，`1.7/Defs/Things_buildings/DMSNF_Production_NonAuto.xml`
  - 备注：当前重点就是“数值考量 + 数值修改”。

## 待办

（暂无）

## 已废弃

- ⚪ `PR-002`（T2）— 可折叠太阳能帆板
  - 废弃原因：整条功能已随 `feat/purer-frontier` 的 `NF-6`（2026-11-20）删除——`CompFoldableSolarArray` / `CompProperties_FoldableSolarArray` 与 `DMSNF_Electricity.xml` 中的注释块全部清除，8 张四向贴图暂留。
  - 原关联文件：`1.7/Defs/Things_buildings/DMSNF_Electricity.xml`（原注释块），`Source/DMSNF/FoldableSolarArray/`（已删除）

## 已完成

- ✅ `PR-003`（T2）— CompPowerBuffer 改造联动
  - 验收标准：带 `CompPowerBuffer` 的生产设施（如 `DMSNF_Fueldrillingwell`、`DMSNF_DeepDrill_Auto`）在安装/卸载改造后，电网上的充能瓦数与维持瓦数能反映 `RetrofitDef` 的耗电偏移与乘数（与 `CompRetrofittable` 缓存一致）；改造 UI/检视中耗电描述与实际一致；无与缓冲锁定、耀斑、断网逻辑的回归。
  - 关联文件：`Source/DMSNF/AutoFacilities/CompPowerBuffer.cs`，`Source/DMSNF/Retrofit/Core/CompRetrofittable.cs`，`1.7/Defs/Things_buildings/DMSNF_Production.xml`（`DMSNF_Fueldrillingwell`、`DMSNF_DeepDrill_Auto`）；若需与 Fortified 工作台统一公式，可参考 `Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs` 中 `Patch_Fortified_WorkTableAutonomous_RetrofitPower`。
  - 备注：已完成两档功率联动（基础档瓦数 + 基础×乘数 + 固定偏移，并 clamp），并保持 `"retrofitted"` 信号触发重算。缓冲参数已 Def 化（上限、充放速率），新增可选宽松解锁参数 `unlockGraceUpdates`，并完成通用命名重构（旧类名保留兼容别名）。

## 关联审查问题

详见 [CodeReview 分表](./TODO_CodeReview.md)，属于 Production/AutoFacilities 模块的条目：

- ✅ `CR-M8`（P1）— CompPowerBuffer.CompTick 每 tick TryGetComp 未缓存（2026-08-02 字段缓存）
- ✅ `CR-M9`（P1）— Building_AutoFacilityBuffered.DrawAt 每帧 GetComp（2026-08-02 SpawnSetup 缓存）
- ⚪ `CR-S5`（P1）— CompFoldableSolarArray.cs 散落根目录（关联 PR-002；代码已随 `NF-6` 删除，条目仅存档案）

---

## 关联模块：RailAutomation（河姆渡）

> 来源：`RailAutomation_Research.md` §12/§13、`RailAutomation_Introduction.md` §11/§12 与当前代码查证。
> 只列当前仍未完成 / 待验证项；完整设计、实机记录与已撤回决策见 [RailAutomation_Research.md](./RailAutomation_Research.md)。

### 待验证

- ✅ `RA-001`（T1）— 近期修复批实机回归
  - 验收标准：读档停在装货 / 卸货 / 干活 / 道岔 / 充电节点后能继续走；Fortified 多段台账或仓空时能由任意河姆渡收尾并产出；组件迟到注入后轨道指令能重建；控制终端 gizmo 能打开轨道控制中心，断电时置灰。
  - 关联文件：`Source/DMSNF/RailAutomation/Comp_RailRider.cs`、`Comp_RailWorker.cs`、`JobDriver_OperateAutonomousBench.cs`、`MapComponent_RailCommands.cs`、`Comp_RailControlTerminal.cs`
  - 备注：本批已通过构建 / 单测 / 配置校验，但尚未游戏内实测。

- ✅ `RA-002`（T1）— “仅机械体 / AnyMech”台账实机验证
  - 验收标准：普通台与 Fortified 台的台账界面出现 AnyMech；设为仅机械体后殖民者不接单、河姆渡能接单。
  - 关联文件：`Source/DMSNF/RailAutomation/HarmonyPatches_RailCompatibility.cs`
  - 备注：`Patch_MechWorkUtility_AnyWorkMechCouldDo_Rail` 已实现，待游戏内确认。

### 待办

- ⬜ `RB-001`（T2）— 基站 / 轨道专用 gizmo 图标与正式贴图
  - 验收标准：基站、道岔、收料仓、机体编号、控制终端使用专用图标；轨道 / 站点 / 基站使用正式贴图。
  - 关联文件：`Textures/`、`1.7/Defs/Things_buildings/DMSNF_RailBaseStation.xml`、`DMSNF_RailStations.xml`、`DMSNF_RailTrack.xml`
  - 备注：当前为 DMS Drone Platform 与 `TexCommand` 占位，等美术资源。

- ✅ `RB-002`（T2）— 基站诊断与全局总览
  - 验收标准：`Dialog_RailDiagnostics` 能发现基站无停靠轨道 / 无电 / 制造配置无效 / 容量已满 / 自动放出关闭但仍有存放；`Dialog_RailControlHub` 显示基站容量、电力、制造状态，河姆渡条目显示归属。
  - 关联文件：`Dialog_RailDiagnostics.cs`、`Dialog_RailControlHub.cs`
  - 备注：已完成；停靠方向未知保留给有机械体上下文时再判，避免误报。

- 🟡 `RB-003`（T1）— 基站数值与制造平衡实测
  - 验收标准：基站造价、制造 `75 Tungsteel + 1 ComponentIndustrial`、`10000 tick`、`250W` 与 `50 能量/天` 进入玩家实测，汇总平衡结论。
  - 关联文件：`DMSNF_RailBaseStation.xml`、`Comp_RailBaseStation.cs`
  - 备注：功能已验收，数值待实机。

- ⬜ `RB-004`（T2）— 多基站 / 归属 / 跨档回归
  - 验收标准：同网络多基站、归属转移、容量占满、基站被毁、读档与跨图回归全部通过。
  - 关联文件：`Comp_RailBaseStation.cs`、`Comp_RailUnitId.cs`
  - 备注：收口第 2 轮任务。

- ⬜ `RB-005`（T3）— 基站 v2 / 轨道物流进阶（C 方向）
  - 验收标准：先出设计拆解，再决定输入过滤、跨基站调度、装货缓冲、ASF 软适配、线路编辑器等子项的优先级。
  - 关联文件：待定
  - 备注：收口完成后启动；不绕过原版派单，不引入 JobGiver / 通用寻路。

- 🟡 `RB-007`（T1）— 基站输入仓硬过滤
  - 验收标准：输入仓只接受当前制造配方材料；旧存档兼容不在验收范围内（迁移逻辑仅作为已实现细节保留）。
  - 关联文件：`Comp_RailBaseStation.cs`、`RailDemoKit.cs`
  - 备注：代码已完成；硬过滤待实机验证，旧存档迁移不再作为验收项。

- 🟡 `RB-009`（T1）— 装货站过滤
  - 验收标准：`CompRailLoadFilter` 默认关闭（旧行为）；开启后只捡白名单物品；诊断能发现“过滤开启但白名单为空”。
  - 关联文件：`Comp_RailLoadFilter.cs`、`Comp_RailFreight.cs`、`DMSNF_RailStations.xml`、`Dialog_RailDiagnostics.cs`
  - 备注：代码已完成，待实机验证。

- 🟡 `RB-010`（T1）— 卸货目标优先级
  - 验收标准：`CompFeedContainer.unloadPriority` 可配置；卸货时优先选择可接收且优先级最高的仓，同优先级按稳定顺序。
  - 关联文件：`Comp_FeedContainer.cs`、`Comp_RailFreight.cs`
  - 备注：代码已完成，待实机验证。

- 🟡 `RB-012`（T2）— 轨道物流总览与诊断
  - 验收标准：控制中心显示装货过滤、收料仓优先级/绑定、河姆渡携带物与归属；体检能发现装货过滤空白名单、卸货站多仓同优先级等问题。
  - 关联文件：`Dialog_RailControlHub.cs`、`Dialog_RailDiagnostics.cs`
  - 备注：代码已完成，待实机验证。

- 🟡 `RB-011`（T2）— 一个工作台绑定多仓 / 聚合供料
  - 验收标准：工作台可绑定多个收料仓，配料从所有绑定仓汇总挑选；同一台工作台仍由原版预约逻辑保证独占。
  - 关联文件：`MapComponent_RailCommands.cs`、`Comp_FeedContainer.cs`、`Comp_RailWorker.cs`、`JobDriver_DoStagedBill.cs`
  - 备注：代码已实现，单一 `TargetIndex.C` 已移除，反查表改为“工作台 → 收料仓列表”；同时支持一个收料仓绑定多个工作台。待实机验证。

- ⬜ `RA-003`（T1）— `RailDrawGuard` 临时兜底收口
  - 验收标准：拿到 `轨道叠加层绘制异常` 堆栈后定位并修掉空引用，删除 `RailDrawGuard.cs` 与五处 try/catch；若始终无法复现，再评审是否保留兜底。
  - 关联文件：`Source/DMSNF/RailAutomation/RailDrawGuard.cs`、`Comp_FeedContainer.cs`、`Comp_RailBranch.cs`、`Comp_RailCommandSource.cs`、`Comp_RailRider.cs`、`MapComponent_RailCommands.cs`
  - 备注：当前为诊断用临时层，见 Research §18.3。

- ✅ `RA-004`（T2）— 轨道方向 / 站点检视面板补全
  - 验收标准：选中方向轨道时显示当前朝向；站点检视至少显示作用范围与关键状态；不参与 tick。
  - 关联文件：`Source/DMSNF/RailAutomation/Comp_RailCommandSource.cs`
  - 备注：站点作用范围已有绘制，方向轨道检视仍缺。

- ⬜ `RA-005`（T2）— 专用 gizmo 图标与轨道 / 站点贴图
  - 验收标准：道岔 / 收料仓 / 机体编号 / 控制终端使用专用图标；轨道与站点使用正式贴图，不再出现原版小货架 `drawSize (2,2)` 溢出邻格。
  - 关联文件：`Textures/`、`1.7/Defs/Things_buildings/DMSNF_RailStations.xml`、`DMSNF_RailTrack.xml`、各 Rail comp 的 `icon = ...`
  - 备注：当前 `TexCommand` 只是占位。

- ✅ `RA-006`（T2）— Fortified / 原版更新后的反射兼容巡检
  - 验收标准：Fortified 或 RimWorld 升级后，`TickInterval` / `PlayEffecter` 与 `WorkGiver_DoBill.TryFindBestBillIngredientsInSet` 反射仍能解析；失败时明确报错，不静默退化。
  - 关联文件：`Source/DMSNF/Retrofit/Core/FortifiedBenchUtility.cs`、`Source/DMSNF/RailAutomation/JobDriver_DoStagedBill.cs`
  - 备注：已新增 `FortifiedBenchUtility.ValidateReflection` 与开发者菜单「DMSNF: 轨道反射自检」；升级后先跑该自检。

- ⬜ `RA-007`（T3）— 建设预览与 L 形拖拽体验
  - 验收标准：铺轨时能看到箭头 / 下一格方向 / 是否接上既有轨道；L 形拐角不用分两次拖拽。
  - 关联文件：`Source/DMSNF/RailAutomation/HarmonyPatches_RailDesignator.cs`
  - 备注：当前已复用原版 Line 拖拽 + 自动朝向，L 形仍需两次。

- ✅ `RA-008`（T3）— 抽三个 Comp 的生命周期助手
  - 验收标准：`Comp_RailCommandSource` / `Comp_RailChargeNode` / `Comp_RailBranch` 的 spawn / despawn / swapMap 写擦逻辑共用助手，行为不变。
  - 关联文件：上述三个 Comp、`Comp_RailGridProjector.cs`
  - 备注：已抽出 `CompRailGridProjector` 基类，三个 Comp 只保留 `ProjectToGrid` / `ClearFromGrid`。

- ✅ `RA-009`（T3）— `RailDebugLog.Log` 惰性拼串
  - 验收标准：未开启调试日志时不产生字符串分配；行为与日志内容不变。
  - 关联文件：`Source/DMSNF/RailAutomation/RailInfrastructure.cs` 及各调用点
  - 备注：当前调用点先拼串再判 `Enabled`。

- ✅ `RA-010`（T3）— `CompRailWorker.failReason` 优先级 / 合并
  - 验收标准：检视面板显示最相关原因（占用 / 缺料 / 未装改装 / 未绑仓等），不再固定只记第一个。
  - 关联文件：`Source/DMSNF/RailAutomation/Comp_RailWorker.cs`
  - 备注：Note 级 UX 改进。

- ✅ `RA-011`（T3）— `StandTicks` 可配置或文档化
  - 验收标准：`JobDriver_OperateAutonomousBench.StandTicks = 240` 要么进设置 / Def，要么在文档中明确为设计常量。
  - 关联文件：`Source/DMSNF/RailAutomation/JobDriver_OperateAutonomousBench.cs`
  - 备注：已明确为设计常量，并在代码注释与 Research §8.2 / §12.2 文档化；不参与存档。

- ✅ `RA-012`（T3）— 静态缓存假设收口
  - 验收标准：为 `CompRailRider.PowerCell` 缓存和 `MapComponent_RailCommands.railDefs` 静态缓存补明确注释 / 失效条件；如支持运行时增删 comp，再补失效逻辑。
  - 关联文件：`Source/DMSNF/RailAutomation/Comp_RailRider.cs`、`MapComponent_RailCommands.cs`
  - 备注：已补注释与失效条件说明；当前运行模型下仍由 spawn 期一次性注册保证。

- ✅ `RA-013`（T3）— 清理冗余判空 / 双重钳制
  - 验收标准：删除 `Comp_RailBranch.EvaluateOutput` 的 `itemFilter != null` 冗余判空；确认 `Dialog_RailSwitch` 电量阈值双重钳制是否有必要，无必要则删。
  - 关联文件：`Comp_RailBranch.cs`、`Dialog_RailSwitch.cs`
  - 备注：`itemFilter` 冗余判空已删；电量阈值双重钳制确认对 ± 步进仍有必要，保留。

- ✅ `RA-014`（T1）— 全局轨道叠加层不可见
  - 验收标准：打开叠加层后能看到轨道方向线、道岔出口与机械体路径预览。
  - 修复：`GenDraw.DrawLineBetween` 的端点改用 `AltitudeLayer.MetaOverlays`，避免画在地形 / 建筑图层下面。
  - 关联文件：`MapComponent_RailCommands.cs`、`Comp_RailBranch.cs`、`Comp_RailRider.cs`
  - 备注：本轮实机前修复；用户反馈原来看不到，疑似图层问题。

### 长期研究（不排期）

- ASF（Adaptive Storage Framework）可选软适配：当前可共存但功能不互通，不建议进入核心。
- 中央数量仓储 / WLSL 式控制器：只作为独立可选模块研究，必须解决工作台独占与不绕过原版派单。
- 线路元数据 / 线路编辑器：后期可研究将编辑器数据编译回现有 `byte` / `int` 网格。
