# TODO - SpaceProject

## 内容有：

太空项目整体：发射台、火箭、任务载荷、终端 UI、在轨逻辑、空间站、深空探索。

> 注：本分表由原 `TODO_SpaceLaunch.md` 改名而来，范围从「航天这一条线」扩大为「太空项目整体」。`SP-001`（2026-11-28）已完成目录与命名空间重排：旧源码目录 `Source/DMSNF/SpaceLaunch/` 与 `Source/DMSNF/SpaceResearch/` 统一迁入 `Source/DMSNF/SpaceProject/`（按 PFL 功能桶分为 `Gameplay/Launch`、`Gameplay/LaunchComplex`、`Gameplay/EngineTesting`、`Gameplay/Program`、`Platform/Defs`、`Presentation/Windows`、`Debug`），命名空间 `DMSNF.SpaceLaunch.*` / `DMSNF.SpaceResearch` → `DMSNF.SpaceProject.*`。

> ⬜待办 🔵进行中 🟡待验证 ✅已完成 ⚪已废弃/已移交 ｜ 优先级 T0~T3（详见 [总表](../TODO.md)）

## PF 依赖说明

以下任务的框架层由 [PioneerFramework](https://github.com/lCNiMiNCL/PioneerFramework)（PF）提供，DMSNF 负责填充内容。PF 未接入前，框架部分无法动工；DMSNF 侧可先行准备 Def 数据与数值配置。

- 依赖 PF 框架：`SL-001`、`SL-003`、`SL-006`；`SL-009` 已移交 PioneerFrameworkLite
- DMSNF 独立（不依赖 PF）：`SL-002`、`SP-001`、`SP-005`、`SP-006`、`SP-007`

## 待办

### 依赖 PF 框架

- ⬜ `SL-001`（T0）— 终端 UI 与基础轨道控制逻辑接入 ｜ 框架依赖 PF
  - 验收标准：终端能打开轨道控制窗口，至少能看到在轨设施基础列表和数量。
  - 关联文件：`1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Control_Terminal.xml`，`Source/DMSNF/SpaceProject/Gameplay/Launch/`
  - PF 框架：终端窗口系统、轨道数据管理框架
  - DMSNF 内容：终端 UI 具体页面布局、在轨设施 Def 数据接入
  - 备注：终端建筑已做，UI 和逻辑未接上；需三人协作：白夜（美术）、追踪虫（前端）、星羽（后端）。框架部分待 PF 接入。
- ⚪ `SL-009`（T0）— 发射台建造火箭入口与蓝图生成 ｜ 已移交 PioneerFrameworkLite（外部依赖，不在本仓库）
  - 验收标准：选中发射台时出现“建造火箭”按钮；点击后弹出悬浮菜单可选择火箭型号；选择后在发射处生成对应火箭蓝图。
  - 关联文件：`Source/DMSNF/SpaceProject/Gameplay/Launch/`，`1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Control_Terminal.xml`，`1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml`
  - PF 框架：悬浮菜单系统、蓝图生成框架
  - DMSNF 内容：火箭型号定义（贴图已有，见 SL-008）、建造配方
  - 备注：已移交 PioneerFrameworkLite：火箭建造与蓝图生成整体由外部框架承接，不在本仓库实现（原返回舱重建入口已随 `NF-1` / `NF-4` 删除）。
    - **2026-11-20 更新**：重建入口与回收链均已删除（2026-11 清理批次 `NF-1` / `NF-4`，见[归档 CodeReview 分表](./archive/TODO_CodeReview.md)）。
    - **2026-11-24 更新（`NF-8`）**：DMSNF 侧火箭建造入口已全部删除（CV-3 / CV-1 摘掉 `designationCategory` 与建造数据），重型线（CV-12 / CV-8 / CV-10）整线删除；本仓库只保留发射台 `DMSNF_LaunchpadS/L`、燃料口居中补丁、发射/离港特效与 CV-3 / CV-1 的发射数据。PFL 接入前，火箭只能由开发者模式生成。
- ⬜ `SL-003`（T1）— 任务载荷客制化流程 ｜ 框架依赖 PF
  - 验收标准：做出“任务载荷客制化”流程，发射前可配置并校验容量。
  - 关联文件：`Source/DMSNF/SpaceProject/Gameplay/Launch/`，`1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml`
  - PF 框架：客制化 UI 框架、容量校验逻辑
  - DMSNF 内容：载荷类型定义、容量数值
  - 备注：这项和终端 UI、发射流程要一起看。框架部分待 PF 接入。
- ⬜ `SL-006`（T2）— 空间站地图 + 轨道装配回运闭环 ｜ 暂缓 ｜ 框架依赖 PF
  - 验收标准：空间站地图 + 轨道装配回运形成完整闭环。
  - 关联文件：`Source/DMSNF/SpaceProject/Gameplay/Launch/`
  - PF 框架：自定义地图系统、装配系统框架
  - DMSNF 内容：空间站布局、装配配方
  - 备注：暂缓。恢复条件：PF 接入 + `SL-001`~`SL-003` 都进入稳定状态后再排。

### 空天计划下一步（DMSNF 侧）

优先级：`SP-003`（外部阻塞，含载荷装载 `F4-7`）→ `SP-006` / `SL-001` / `SL-006`；`SL-002` 已落地 3 条 T1 民用配方，待实机验证。

- ⬜ `SP-006`（T1）— 空天研究项目实际解锁物
  - 验收标准：13 个 `DMSNF_ASP_*` 中，除 `RocketPropulsion` 解锁试车台外，其余项目至少有一个实际解锁物（建筑/物品/能力/配方），或明确标注为“仅门槛”并在研究页描述里说明。
  - 关联文件：`1.7/Defs/Research/SpaceProject/DMSNF_SpaceResearchProjects.xml`，`1.7/Defs/` 对应建筑/物品/配方
  - 备注：当前 10 个后期门槛还被 PFL 阻塞（`SP-003`），解锁物可以并行准备，但实机验证要等 PFL 或 DevMode 补记录。
    - **2026-11-28 进展**：`DMSNF_ASP_SuborbitalSounding` 已有实际解锁物——3 条载荷生产配方（`DMSNF_Make_SpaceSurveillancePayload` / `DMSNF_Make_DataRelayPayload` / `DMSNF_Make_SpaceStationModulePayload`，见 `SL-002`）。这是 13 个项目里第 2 个有解锁物的（第 1 个是 `RocketPropulsion` 解锁试车台）。
- 🔵 `SP-007`（T2）— 空天计划收尾（配置防回归、英文、文档）
  - 验收标准：`validate_config.py` 增加“空天计划项目不得写 `SimpleResearchBench`”防回归；既有发射台/火箭缺失的英文 DefInjected 补齐；`SpaceResearch_Program.md` 的计数/DLL/验收记录与实机结果同步。
  - 关联文件：`tools/validate_config.py`，`1.7/Languages/English/DefInjected/`，`Source/DMSNF/Docs/SpaceResearch_Program.md`
  - 备注：低优先级；`SimpleResearchBench` 问题已在 `0a83098` 修复，防回归避免复发。
    - **2026-11-28 进展**：`validate_config.py` 新增三条静态闸门（`validate_class_references` / `validate_texpaths` / `validate_space_research_bench`），均做过故障注入验证——故意写坏类名、坏 texPath、`SimpleResearchBench` 各触发一次 FAIL 后复原。
      - 类名：XML 的 `thingClass` / `Class=`（允许 `, AssemblyName` 后缀）/ `driverClass` / `giverClass` / Def 元素名，共 403 条，必须解析到 `Source/DMSNF` 的 `namespace.type`。
      - 贴图：XML 的 `texPath` 与 C# 里 `"Things/…"` 字面量，共 68 条；按 RimWorld 实际加载规则判定（`Graphic_Single` 查 `<path>.png`；`Graphic_Multi` 查方向图，缺方向互镜像/回退，见 `Verse/Graphic_Multi.cs:71-140`；`Graphic_Collection` 家族按同名目录查，见 `Graphic_Collection.Init` 用 `ContentFinder.GetAllInFolder`），原版与 DMS 核心模组的贴图走 `EXTERNAL_TEXPATH_PREFIXES` / `EXTERNAL_TEXPATHS` 放行。
      - 研究台：扫描全部配置 XML（不限 `Defs/Research/`），`DMSNF_ASP_*` 不得写 `SimpleResearchBench`，覆盖 13 个项目。
    - 剩余：英文 DefInjected 补齐、`SpaceResearch_Program.md` 与实机结果同步。

### 依赖 PFL 飞行事件

- ⬜ `SP-003`（T0）— PFL 飞行事件接入
  - 验收标准：PFL 在发射/入轨/再入/交会/组装/深空成功路径调用 `AerospaceProgramUtility.Notify*`，DMSNF 侧 10 个被阻塞门槛按顺序可完成；探空火箭、重型火箭、轨道地图/空间站内容由 PFL 提供。
  - 关联文件：`Source/DMSNF/SpaceProject/Gameplay/Program/AerospaceProgramUtility.cs`，`Source/DMSNF/SpaceProject/Platform/Defs/AerospaceActivityDef.cs`，`Source/DMSNF/Docs/SpaceResearch_Program.md`
  - 备注：DMSNF 侧 API、活动数据与校验已就绪；`Notify*` 会拒绝前置研究未完成的提前上报。SP-002 已实机验收通过；当前 `validate_config.py` 报告 1/11 门槛可由试车台独立完成，其余 10 个等待 PFL/原版飞行事件。PFL 接入前不建议用抽象任务假造这些记录。
    - **2026-11-28 调研（PFL `refactor/chain-b-only-20261121` @ `3579665`，只读）**：PFL 目前**没有任何物品装载链路**。`RocketDesignSpec.payloads` 只写不读（唯一写入点 `LaunchService.CreateDebugDesign` 零调用方）；`IPayloadCarrier` / `IPayloadDeployer` 只有接口声明、零实现零调用；`ShipPartDef` 无任何载荷容量字段；`LaunchService.cs:215-224` 强制 `CabinType=None`、`Map=null`。官方 `1.7时代MD文档/DEVELOPMENT_GUIDE.md:1009-1021` 的 F4 接入点**全部 ⬜**，其中 **F4-7「载荷部署正式化 = 对接 11 款载荷入轨」** 正是本项与 `SL-002` 的对接点。结论：DMSNF 侧不抢跑，等 PFL 落地后再接。

### DMSNF 独立

- 🟡 `SL-002`（T0）— 载荷生产 Recipes
  - 验收标准：补齐载荷生产入口，玩家能在工作台做出民用/军用基础载荷。
  - 关联文件：`1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml`（2026-11-28 新增），`1.7/Defs/Things_item/SpaceProject/DMSNF_SpaceItem.xml`
  - 备注：3 条 T1 民用配方已落地，**待实机验证**（2026-11-28）。
    - 台子 `TableMachining`（机械加工台，建造需 `Machining`）；门槛统一 `DMSNF_ASP_SuborbitalSounding`（当前唯一可由试车台独立完成的 ASP 项目）；技能 8 / 8 / 12；工时 45000 / 40000 / 180000。
    - 材料：监视 60 钢 + 6 零部件 + 20 金属陶瓷；中继 50 + 5 + 10；站模块 400 + 30 + 200。
    - 环境：挂 `Fortified.ModExt_EnvironmentalBill`（`OnlyInCleanliness`，阈值 `0.1`）。语义 = 房间**平均洁净度 ≥ 0.1**，即必须铺洁净地面（无菌砖 0.6/格、普通铺装 0、土壤 −1）。户外与超大房间不参与房间统计（`Room.ProperRoom` 对 `TouchesMapEdge` 返回 false；`RegionCount > 60` 也跳过），`Room.GetStat` 回落 `roomlessScore = 0`，`0 < 0.1`，所以户外一律暂停。依据 `Fortified.EnvironmentUtility.InCleanRoom` + `RoomStatWorker_Cleanliness.GetScore`；`Fortified.*` 类名由 `validate_config.py` 的 `validate_external_class_references` 白名单盯着（覆盖 17 处引用）。
    - 未做：4 个民用 T2、3 枚弹头、UOSF 共 8 个载荷；英文 DefInjected（留给 `SP-007`）；**产物暂无上箭出口**——PFL 装载链路未实现（见 `SP-003` 的 2026-11-28 调研），等 PFL `F4-7`。
    - 已知取舍（2026-11-28）：
      - 保留 `unfinishedThingDef`：换来 `UnfinishedThing.BillOnTableForMe` 的收尾复查；代价是搬运半成品途中环境变差会卡住，且 bill 不会换成 `Bill_Production_Environmental`——该类的 `StatusString` 只在工作台挂了豁免设施时才输出，当前没有豁免设施，所以换类本身没有 UI 收益。
      - `DMS_TableMachinePrinter` 的 `inheritRecipesFrom` 只有 `ElectricSmithy`（DMS 核心 `DMS_Production.xml:216-220`），不会继承这三条；将来若把 `TableMachining` 加进继承列表，需复验 `EnvironmentalBillGate.Suspend` 对 `Building_WorkTableAutonomous` 的 `Cancel()` 分支。
- ⬜ `SP-009`（T2）— 电推进 / 热核试车改用专属工质
  - 验收标准：电推进试车与热核发动机试车不再共用化合燃料，各自使用新的工质物品（ThingDef + 生产配方 + 图标），`fuelCost` 与 `fuelDef` 按型号分开；化学试车仍用化合燃料。
  - 关联文件：`1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml`，`1.7/Defs/Things_item/`（新工质），`1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml`，`Source/DMSNF/SpaceProject/Gameplay/EngineTesting/CompProperties_AerospaceFacility.cs`
  - 备注：当前三种发动机统一用化合燃料占位（`fuelCost` 一律 200）。`fuelDef` 是**设施级单值**，一个试车台只能配一种工质；拆分时要把「工质取哪个 Def」从设施挪到活动级（或按 `stagedActivity` 查表），再补两种新工质与配方。
- ⬜ `SP-014`（T2）— VAB 垂直总装与垂直转运
  - 验收标准：VAB 建筑内完成火箭垂直总装，成品经垂直转运（爬行器 / 转运轨道）送到发射台后再发射；组装逻辑复用 PFL 的 `CompRocketAssembler`（`Source/PioneerFramework/Gameplay/GroundAssembly/CompRocketAssembler.cs:53`，状态机 `Idle/Designing/Building/Complete/Launching`），DMSNF 侧只提供容器与转运。
  - 关联文件：`Source/DMSNF/SpaceProject/Gameplay/`（新增 `Vab/` 桶，暂未创建）
  - 备注：PFL 的组装器是「组装器即发射台」模型——完工不生成中间物、原地倒计时发射（`launchDelayGameSeconds = 10f`）。接法是读 `State`，到 `Complete` 时**不调** `BeginLaunch`，改由 DMSNF 的转运流程接管（`DoLaunch()` 为 private，不调 `BeginLaunch` 就停在 Complete）。VAB 系统可能后续移交 PFL 侧。
- ⬜ `SP-015`（T2）— 接 PFL 飞行生命周期钩子
  - 验收标准：DMSNF 各型号火箭实现 `PioneerFramework.Launch.IRocketStageHooks`（`StageSeparate` / `StageRecover` / `StageReturnHome`），由 PFL 在发射、推进、销毁节点回调。
  - 关联文件：`Source/PioneerFramework/Gameplay/Launch/IRocketStageHooks.cs`，`Source/DMSNF/SpaceProject/Gameplay/Launch/`
  - 备注：接口注释原文即「DMSNF 各型号火箭通过实现此接口接入 PFL 发射生命周期」。依赖 SP-003（PFL 飞行事件接入）一并落地。
    - **2026-11-28 调研**：`IRocketStageHooks` 在 PFL 全库仅定义处一处（`Gameplay/Launch/IRocketStageHooks.cs:9`），零实现、零调用。另：DMSNF 当前 `Source/DMSNF/DMSNF.csproj` **不引用** `PioneerFramework.dll`（只引用 0Harmony / Assembly-CSharp / Fortified / UnityStubs / Waylith），实现该接口前需先给工程加 PFL 引用。

## 已完成

- ✅ `SP-001`（T2）— 源码目录与 Def/贴图按 PFL 分类重排（SpaceLaunch + SpaceResearch → SpaceProject）
  - 验收标准：源码目录、命名空间、Def 目录、贴图目录四者统一到 PFL 的功能桶；XML 类名引用、texPath、csproj 路径、using 全部同步；编译通过且游戏内行为无回归。
  - 关联文件：`Source/DMSNF/SpaceProject/`，`1.7/Defs/Things_buildings/SpaceProject/`，`1.7/Defs/Research/SpaceProject/`，`Textures/Things/Building/SpaceProject/`，`Source/DMSNF.Tests/DMSNF.Tests.csproj`
  - 备注（2026-11-28 完成，待实机验收）：对齐 PFL（本地克隆 `refactor/chain-b-only-20261121` @ `3579665`）的功能桶 `Launch` / `LaunchComplex` / `EngineTesting` / `Program`，桶名在源码、Def、贴图三处同名。
    - 源码 43 个 `.cs` → `SpaceProject/Gameplay/{Launch,LaunchComplex,EngineTesting,Program}`、`Platform/Defs`、`Presentation/Windows`、`Debug`；命名空间按 PFL 规则「架构层目录不参与」只取功能名（见 `Implementation_Guide.md` §5 例外条款）。
    - Def 14 个 XML → `Things_buildings/SpaceProject/{LaunchComplex,Launch,EngineTesting}`、`Research/SpaceProject`、`Things_item/SpaceProject`、`Effects/SpaceProject`。
    - 贴图 19 → 18 张 → `Textures/Things/Building/SpaceProject/{LaunchComplex,Launch,EngineTesting,Shared}`；删除无引用的 `ExperimentalEngine.png`。
    - 类名统一大小写：`Building_DMSNFLaunchpadS/L` → `Building_DMSNFLaunchPadS/L`；`DMSNF_SpaceResearchDefOf` → `DMSNF_SpaceProjectDefOf`；`DMSNF_LauncherPad.xml` → `DMSNF_LaunchPad.xml`。
    - 引用同步：XML 类名 55 处（含 `AerospaceActivityDef` 14 对元素名）、texPath 17 处 + `Building_EngineTestStand.cs` 常量 1 处、Tests csproj 4 条 `Compile Include`、`validate_config.py` 的 Research 扫描改 `rglob`（文件下沉 `Research/SpaceProject/` 后原 `glob` 扫不到）。
    - 未改名：`defName` 全部不动（存档兼容）；`SpaceResearch_Program.md` 等文档路径已同步。
    - 验证：`dotnet build -c Release` 0 警告 0 错误；`dotnet test` 145 通过；`validate_config.py` 全绿；自排查 79 条 texPath（含原版贴图）与 C# 常量，`SpaceProject` 相关全部可解析。
    - 命名决定（2026-11-28）：类名与内部方法统一到 PFL 的 `LaunchPad` 拼写（`Building_DMSNFLaunchPadS/L`、`CenteredFuelingPortUtil.IsDMSNFLaunchPad`）；文档 `SpaceResearch_Program.md` 文件名沿用旧名，只改标题，避免断链。

- ✅ `SP-008`（T0）— 试车台分步准备、工质加注与三类事故
  - 验收标准：窗口按状态切换（选类型 / 设工质 / 等待加注 / 待点火 / 试车中）；确认后由 Hauling 作业按「工质 → 钢铁 → 零部件」搬运真实物品，搬齐才能点火；操纵台 gizmo 下令开始；火灾 / 爆炸 / 脱落三类事故可触发，脱落分两段飞行、落地爆炸并留残骸与可跳转的信件。
  - 关联文件：`Source/DMSNF/SpaceProject/Presentation/Windows/Dialog_EngineTestStand.cs`，`Comp_AerospaceFacility.cs`，`EngineTestAccidentMath.cs`，`EngineTestAccidentFx.cs`，`WorkGiver_AerospaceRefuel.cs`，`JobDriver_HaulFuelToTestStand.cs`，`1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineWreck.xml`
  - 备注：2026-11-27 分轮实机确认通过：分步窗口、工质加注、三类事故、脱落两段飞行（升空 2.5 s / 下落 6 s）、落地爆炸与「发动机坠落」信件。最后追加的整备耗材（钢铁 / 零部件走同一条搬运链、点火清零）待实机复核。老存档不兼容：台内原有化合燃料会消失。

- ✅ `SP-005`（T1）— 试车台点火表现、风险与数值
  - 验收标准：视觉上喷口有火焰、尾焰沿轴线定向喷射并在墙前停住、完成时无爆炸；数值上复核三种试车工作量（7500 / 10000 / 12500）、各 200 燃料、120 °C 注热目标、8 邻格灼伤与 5000 tick 特效窗口在实机中的节奏；可选点火失败/爆炸/受伤风险。
  - 关联文件：`Source/DMSNF/SpaceProject/Gameplay/EngineTesting/Comp_AerospaceFacility.cs`，`Source/DMSNF/SpaceProject/Gameplay/EngineTesting/EngineTestHazardFx.cs`，`1.7/Defs/Effects/SpaceProject/DMSNF_Flecks.xml`，`1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml`，`1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml`
  - 备注：表现部分 2026-11-27 实机看过并通过（定向尾焰、白色蒸汽、撞墙停住、完成无爆炸），提交 `411d970`；同一轮修掉 `tickerType` / `drawerType` 缺失、闲置图偏移、控制台空闲文案与 north 面偏移。数值同日复测：`a8b0e71` 把注热目标提到 120 °C 后，12×7 有屋顶的房间内试车能达到 120 °C，8 邻格灼伤伤害正常；工时、燃料与 5000 tick 窗口没有逐项量化记录。点火失败、爆炸等随机风险未做，留在缺口清单第 13 条。

- ✅ `SP-004`（T0）— 火箭试车台占地改为 4×3，重算贴图与选中框
  - 验收标准：`DMSNF_EngineTestStand` 的 `<size>` 从 `(5,5)` 改为 `(4,3)`（左右 4 格、上下 3 格）；`drawSize`/`drawOffset` 按 4 格宽底座重新求解，不能只改 size；放置 ghost 底座压南侧格线、左右对称，选中框 4×3，塔身向北溢出合理、不穿到北侧邻居。
  - 关联文件：`1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml`，`Textures/Things/Building/SpaceProject/EngineTesting/EngineTestStand.png`
  - 备注：2026-11-25 完成求解与对照图（`rimworld-building-graphic-align` 的 measure/solve/compare），只改 XML，未重编 DLL。PNG 未动：512×512，content bbox x84-423 y17-488（340×472）。新值 `size (4,3)`、`drawSize (6.024,6.024)`（= 4 × 512/340，保持 1:1）、`drawOffset (0.024,0,1.241)`（底座 340px = 4 格宽 + 南锚）。内容 4×5.553 格：混凝土台体只向北溢出约 0.5 格，再往北约 2 格是 1.9~3.2 格宽的窄龙门架，不遮北侧整格。2026-11-26 实机验收通过（放置 ghost、选中框、建造/拆除/minified、化学试车链路）；老存档的 5×5 试车台会按 4×3 加载，旧存档建议先拆旧台再测。补记：其后 `d80196e` 又把占地改成 4×4、`drawSize 5.818`、`drawOffset (0.023,0,0.5)`（外框 352×445px，塔身向北溢出约 1.06 格），几何值以当前 XML 为准。

- ✅ `SP-002`（T0）— DMSNF 侧空天计划闭环（火箭试车台 + 数据/记录/研究门槛）
  - 验收标准：试车台可建造、可选中、由研究员按 Research 工作推进发动机试车；完成后正确发放航天数据与试验记录；研究页门槛可推进；发射台窗口只读展示 PFL 飞行活动。
  - 关联文件：`Source/DMSNF/SpaceProject/`，`1.7/Defs/Things_buildings/SpaceProject/EngineTesting/DMSNF_EngineTestStand.xml`，`1.7/Defs/Research/SpaceProject/DMSNF_AerospaceActivities.xml`，`Textures/Things/Building/SpaceProject/EngineTesting/EngineTestStand.png`，`Source/DMSNF/Docs/SpaceResearch_Program.md`
  - 备注：已完成并于 2026-11-25 实机验收通过（试车台建造、化学试车、研究项目推进、存读档）。新树 `DMSNF_ASP_SuborbitalSounding` 可由化学试车 + 60 数据独立完成；电推进/热核试车及其余 10 个门槛等待 PFL 飞行事件（`SP-003`）。试车台贴图 512×512，验收时为 4×3（`drawSize 6.024`）；后续 `d80196e` 改为 4×4（`drawSize 5.818`、`drawOffset (0.023,0,0.5)`），几何以当前 XML 为准。

- ✅ `SL-007`（T0）— 大型火箭发射特效
  - 验收标准：补齐大型火箭发射特效，覆盖大型火箭点火、升空与离场关键阶段，并与现有小型火箭发射特效表现保持一致。
  - 关联文件：`1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml`，`Source/DMSNF/SpaceProject/Gameplay/Launch/`
  - 备注：已完成。大型火箭发射特效（导流槽柱状烟）已由 `LaunchPadRadialBlastSpawner.SpawnLaunchpadLDiversionColumnSmokeTick` 实现，并由 `MapComponent_DMSNFLaunchBlastFX` 在大型台场景调度。
- ✅ `SL-008`（T0）— 火箭贴图资源
  - 验收标准：补齐 `CV-3`、`CV-1` 火箭贴图资源，至少包含主体与返回舱两类贴图，并在游戏内显示正常。
  - 关联文件：`1.7/Defs/Things_buildings/SpaceProject/LaunchComplex/DMSNF_Rockets.xml`，`Textures/`
  - 备注：已完成。`CV-3`(ZQ)、`CV-1`(R7) 的主体/返回舱贴图已到位（当前位于 `Textures/Things/Building/SpaceProject/LaunchComplex/R7_Rocket.png`、`Textures/Things/Building/SpaceProject/LaunchComplex/ZQ_Rocket.png`、`Textures/Things/Building/SpaceProject/Launch/R7ReturnCarbin.png`、`Textures/Things/Building/SpaceProject/Launch/ZQReturnCarbin.png`，共 4 张）；`CV-12`(SS)、`CV-10`(CZ)、`CV-8`(NG) 及三套重型贴图已随 `NF-8` 删除。

## 已废弃

- ⚪ `SL-004`（T1）— 轨道容量计算 + 数据中继边际递减 ｜ 已删除（2026-08-01）
  - 说明：经考虑后予以完全删除，不再作为 DMSNF 任务。
- ⚪ `SL-005`（T1）— Rectenna 与空间太阳能电站联动 ｜ 已删除（2026-08-01）
  - 说明：经考虑后予以完全删除，不再作为 DMSNF 任务。

## 关联审查问题

详见 [CodeReview 分表](./archive/TODO_CodeReview.md)，属于 SpaceLaunch 模块的条目：

> 下列条目中的代码文件多数已随 `NF-1` / `NF-4` / `NF-8` 删除，仅保留审查历史。

- ✅ `CR-L5`（P0）— RocketBoosterReturnScheduler 三 List 未校验等长
- ✅ `CR-L6`（P0）— FuelingPortGiverAtFuelingPortCell Postfix 仅取首个 Building
- ✅ `CR-L7`（P0）— CurrentSkyfallerSpeed 硬编码 220 分母
- ✅ `CR-L8`（P0）— BuildNeedMap 混用 Named/GetNamedSilentFail
- ✅ `CR-M10`（P2）— RocketReturnedRebuildPatch Get(path,true) ?? BadTex 冗余（2026-08-02 改 reportFailure=false）
- ✅ `CR-M11`（P3）— DiversionChannelRepresentativeCell 参数名 fifteenAlongX 与实参不符（2026-08-02 改名 longAlongX）
- ✅ `CR-M12`（P3）— SpaceLaunch Launchpad vs LaunchPad 大小写三种拼写（2026-08-02 常量/方法名小范围统一，defName/翻译 key/类名不动）
