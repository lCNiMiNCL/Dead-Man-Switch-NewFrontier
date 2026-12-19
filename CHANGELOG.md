# Changelog

本项目版本号以 `About.xml` 的 `modVersion` 为准。

## [Unreleased]

### 构建：依赖基线清单与第三方 DLL 供给校验

- 新增 `tools/rimworld-baseline.json`，记录 RimWorld 1.7 正式版 `Version.txt`、4 个游戏程序集、Harmony 与 Fortified 1.7 的期望版本与 SHA256；文件不含任何 DLL。
- `tools/sync-libs.ps1` 改为先逐项校验基线、全部匹配才同步 `Source/DMSNF/Libs/`，并支持 `-VerifyOnly` 只读预检；Fortified 仍只写入外部引用路径、绝不复制。
- `verify-all.ps1`、`rebuild-dll.ps1`、`check-committed-dll.ps1`、`verify-deterministic.ps1` 在构建前调用 `-VerifyOnly`，基线不匹配时立即停止并提示先同步。
- 完整构建与发布继续在自托管 `build` / `release` workflow 中执行，并在同步依赖后追加 `-VerifyOnly` 复检。
- 补充 Fortified 互操作清单 `Source/DMSNF/Docs/Fortified_Interop_Inventory.md` 及启动时反射目标自检（12 个目标）。
- 参考集基线更新到 RimWorld `1.7.5041 rev1065` / `Assembly-CSharp 1.7.9846.31964`；构建说明补充“无游戏安装时只能做静态检查与纯逻辑测试，不能构建主程序集”。

### 文档与仓库维护

- 收敛协作文档：分支、冲突与未跟踪文件规则统一并入 `CONTRIBUTING.md`，删除重复流程文档；历史设计与审查资料移入 `Source/DMSNF/Docs/archive/`。
- CI 拆分为托管 `checks`（单测、配置校验、格式、参考 DLL 守卫）与自托管 `build` / `release`（完整构建与发布）；本机以 `tools/verify-all.ps1` 与 `tools/verify-deterministic.ps1` 完成完整验证。
- 清理文档与配置中的个人路径与内部协作痕迹，新增脱敏的 RimWorld 1.7 迁移备忘。

### 清理：删除无引用的可折叠太阳能帆板贴图

- 删除 `Textures/Things/Building/FoldableSolarArray/` 下 8 张四向贴图（`FoldSolarArray_{east,north,south,west}.png`、`FoldableSolarArray_{east,north,south,west}.png`）。
- 核对依据：可折叠太阳能帆板功能已在 2026-11 清理批次 `NF-6` 整线删除（见上文第一批清理与 `Source/DMSNF/Docs/archive/TODO_CodeReview.md` 的 `NF-6`），全仓 `1.7/` XML 与 `Source/` 代码均无 `FoldableSolarArray` / `FoldSolarArray` 引用；8 张贴图无任何加载入口。
- 未删除 `Textures/Things/Resource/Ceramet/Ceramet_{a,b,c}.png`（`DMSNF_Ceramet` 使用 `Graphic_StackCount` 的 `texPath=Things/Resource/Ceramet`）与 `MassDriverRocket.png`（无 XML/代码引用但仍待实机确认，保留待议）。

### 修复：自动钻井矿机 / 禁区护盾 贴图与占地对位

- 自动钻井矿机 `DMSNF_DeepDrill_Auto`：贴图为 2160×3840（9:16），原 `drawSize (6.5, 6.5)` 把 9:16 贴图铺进正方片，横向被拉伸约 1.78×；`drawOffset (0,0,-0.5)` 又把整机下压半格，底座落到 3×3 占地之外。改为 `(3.656, 6.5)`（= 6.5 × 2160/3840，保比例）与 `(-0.025, 0, 1.435)`：内容底边（alpha bbox y=3653）压到占地南线；水平按底座板（housing x304-1883，中心 1094）居中，不按含左侧悬臂的整图 bbox（中心 1056）——实机首版用 `+0.041` 时底座整体偏右约 5px。
- 禁区护盾 `DMSNF_Shield_ExclusionZone`：2048² 方图但内容只占画布约 65% 宽、底部留白 27%，原 `(5.5, 5.5)` 且无 `drawOffset`，整机浮在 4×4 北半部、底边离南线约 0.75 格。按「大型建筑」处理为 `(6.4, 6.4)` 与 `(0, 0, -0.541)`：底座压南线，球顶向北溢出约 0.51 格、横向每边约 0.07 格，用出框表现高度；实机首版 `(7, 7)` 的 0.94/0.26 溢出偏大，据此回调。
- 纯 XML 改动：未动贴图、未动 `size`、未改 C#、未重建 DLL。`python tools/validate_config.py` 全绿（本分支 10 项检查；两处 `texPath` 已人工核对，指向现存贴图）。
- 验证：实机第一轮 ghost / 选中框截图与推导一致（钻井底座偏右约 5px、护盾北溢 0.94 格、横向 0.26 格），本轮数值据此回调；第二轮实机仍待确认。
### 新增：载荷生产配方（`SL-002` 三条 T1 民用，待实机验证）

- 新增 `1.7/Defs/Things_item/SpaceProject/DMSNF_SpacePayloadRecipes.xml`，三条 `RecipeDef` 在**机械加工台**（`TableMachining`，建造需 `Machining`）生产民用 T1 载荷：监视（60 钢 + 6 零部件 + 20 金属陶瓷，`workAmount` 45000，Crafting 8）、中继（50 + 5 + 10，40000，8）、太空站模块（400 + 30 + 200，180000，12）。
- 研究门槛统一挂 `DMSNF_ASP_SuborbitalSounding`——当前唯一可由试车台独立完成的空天项目（化学试车 + 60 航天数据），保证 PFL 接入前这批配方就能实机验证。
- 环境要求走 Fortified Feature Framework 的配方环境机制：每条挂 `Fortified.ModExt_EnvironmentalBill`，`OnlyInCleanliness=true`、`CleanlinessRequirement=0.1`。语义为「房间平均洁净度 ≥ 0.1」——逐格平均（`RoomStatWorker_Cleanliness.GetScore`：普通铺装 0、无菌砖 0.6/格、土壤 −1、污渍为负），所以必须铺洁净地面。户外与超大房间不参与统计（`Room.ProperRoom` 对 `TouchesMapEdge` 返回 false，`RegionCount > 60` 同样跳过），`Room.GetStat` 回落 `roomlessScore=0`，`0 < 0.1` 故户外一律暂停。机制接线由 `Harmony_BillUtility.MakeNewBill_PostFix` 自动把 bill 换成 `Bill_Production_Environmental`，**无需写 C#**。
- 修正：阈值最初写成 `0`，与「户外/超大房间 `roomlessScore=0`」相撞，导致户外工作台恒通过（实机复现：机械加工台在户外不停、围墙后因土壤/污渍使平均值为负而停）。改为 `0.1` 后户外 `0 < 0.1` 正确暂停；代价是室内也须铺洁净地面。
- 纯 XML 改动，未动 `DMSNF.csproj`、未重建 DLL；`validate_config.py` 全绿。
- 加固：`validate_config.py` 新增第四道闸门 `validate_external_class_references`——`Class=` 里凡不是 `DMSNF.` / `DMS.` 本地类型、又不在 4 条 `Fortified.*` 白名单内的引用一律 FAIL（当前命中 17 处）。做过故障注入：把 `ModExt_EnvironmentalBill` 改错一个字母后脚本 exit 1 并指出文件与类名，复原后全绿。此前 `Fortified.*` 完全在静态校验之外，FFF 改名或手滑会让环境限制**静默失效**。
- 文案：三条配方描述补「须铺洁净地面（如无菌地砖）且无污渍 / 暂停后需在加工台手动恢复 / 金属陶瓷需烧结炉炼制」，把阈值 `0.1` 的判定口径、暂停不自动恢复的行为与材料来源写进游戏内文本。
- 设计取舍：保留 `unfinishedThingDef`（半成品），换来「半成品搬回台子收尾时再判一次环境」；代价是搬运途中环境变差会卡住半成品，且 bill 不会换成 `Bill_Production_Environmental`——该类 `StatusString` 只在工作台挂了豁免设施时才输出，当前没有豁免设施，换类本身没有 UI 收益。
- 未做：其余 8 个载荷（4 个民用 T2、3 枚弹头、UOSF）；英文 DefInjected 留给 `SP-007`；**产物目前没有上箭出口**——见下条。

### 调研：PFL 装载/载荷链路现状（只读，不改代码）

- 对 PFL 本地克隆 `refactor/chain-b-only-20261121` @ `3579665` 做只读调研：**当前没有任何「把物品装上火箭/飞船」的链路**。
  - 设计期 `RocketDesignSpec.payloads` 只写不读，唯一写入点 `LaunchService.CreateDebugDesign` 全库零调用方；`IPayloadCarrier` / `IPayloadDeployer` 只有接口声明、零实现零调用；`RocketPayloadSpec` 只有 `defName/installPosition/quantity` 三个字段。
  - `ShipPartDef` 无任何载荷容量字段；`CargoComponentData.capacityKg` 汇入 `ShipStats.cargoCapacity` 后零消费者。
  - `LaunchService.cs:215-224` 强制 `CabinType=None`、`Map=null`，地面火箭随后被 `Destroy`；`CompLaunchable_PF` 对 PFL 管理的火箭屏蔽原版发射 gizmo，原版装货 UI 也拿不到。
  - `payload-bay` 载荷舱是真实接线的另一套：释放的是「一份 `RocketDesignSpec` 零件表组成的子飞船」，与 ThingDef 物品无关，且只能由开发模式 Debug 菜单触发。
  - 官方 `1.7时代MD文档/DEVELOPMENT_GUIDE.md:1009-1021` 的 F4（DMS:NF 接入点）**全部 ⬜**，其中 `F4-7 载荷部署正式化 = 对接 11 款载荷入轨` 即对接点。
- 结论与处置：DMSNF 侧不抢跑，`SL-002` 配方先作为产能储备；`SP-003` / `SP-015` / `SP-006` 的备注与 `SpaceResearch_Program.md` 缺口清单已同步这次调研结论。

### 界面：标题被裁切、试车台说明小字删除

- **标题被裁**：两个窗口都把标题矩形写死成 24px 高，而 `GameFont.Medium` 的行高由 `Text.CalcHeight("W", 999)` 量出、大于 24；`Widgets.Label` 底层是 `GUI.Label`，会按矩形裁剪内容，中文字形比 `W` 更高，所以标题底边被切掉。现改为按实际标题测量：`Mathf.Max(Text.CalcHeight(title, width), Text.LineHeightOf(GameFont.Medium))`，量法与 `Dialog_DMSColonialOfficeDeveloper.cs:37` 一致。`Dialog_AerospaceProgram` 的数据行随之从 `+26f` 下移到标题高度之后，列表起点取 `Mathf.Max(inner.y + 48f, inner.y + titleHeight + 20f)`。
- **说明小字删除**：试车台窗口五个状态（选类型 / 设工质 / 等待加注 / 待点火 / 试车中）原本各有一行说明文案，现整行删除：`DrawHeader` 只画标题，`HintFor` 方法与 5 个 Keyed 键（`DMSNF_EngineTestStand_HintChoose/HintCharge/HintLoading/HintReady/HintRunning`）中英两套一并移除。
- 试车台窗口内容起点仍为 `inner.y + 48f`；发射台窗口第二行是**数据行**（航天数据 / 试验记录），保留，只是跟着标题下移。

### 重构：`SpaceLaunch` + `SpaceResearch` → `SpaceProject`（`SP-001`）

- 源码、Def、贴图三者统一按 PioneerFrameworkLite（PFL）的功能桶分类，桶名三处同名：`LaunchComplex`（发射台、火箭建筑、质量加速器、控制终端）、`Launch`（尾焰 / 着陆燃烧 / 切线 Comp、火箭离港 / 进场 skyfaller）、`EngineTesting`（试车台、试车控制台、发动机残骸、引擎分离 / 坠落 skyfaller、事故与危害）、`Program`（航天数据、活动记录、研究门槛）。共用美术（控制台皮肤）单独放 `Shared`。
- 源码 43 个 `.cs` → `Source/DMSNF/SpaceProject/{Gameplay/{Launch,LaunchComplex,EngineTesting,Program},Platform/Defs,Presentation/Windows,Debug}`；命名空间 `DMSNF.SpaceLaunch.*` / `DMSNF.SpaceResearch` → `DMSNF.SpaceProject.*`。`SpaceProject` 按 PFL 规则「架构层目录不参与命名空间」，此例外不影响其他模块。
- Def 14 个 XML → `1.7/Defs/Things_buildings/SpaceProject/{LaunchComplex,Launch,EngineTesting}`、`Research/SpaceProject`、`Things_item/SpaceProject`、`Effects/SpaceProject`。
- 贴图 → `Textures/Things/Building/SpaceProject/{LaunchComplex,Launch,EngineTesting,Shared}`（18 张，删除无引用的 `ExperimentalEngine.png`）。
- 类名 `Building_DMSNFLaunchpadS/L` → `Building_DMSNFLaunchPadS/L`，内部方法 `IsDMSNFLaunchpad` 同步改为 `IsDMSNFLaunchPad`（对齐 PFL 的 `LaunchPad` 拼写）；`DMSNF_SpaceResearchDefOf` → `DMSNF_SpaceProjectDefOf`；`DMSNF_LauncherPad.xml` → `DMSNF_LaunchPad.xml`。
- **存档兼容**：`defName` 一个未改（`DMSNF_LaunchpadS/L`、`DMSNF_Building_CV3R/CV1R`、13 个研究项目、14 个活动全部保持原名），老存档可继续加载。
- 同步：XML 类名引用 55 处、texPath 17 处、`Building_EngineTestStand.cs` 贴图常量 1 处、`DMSNF.Tests.csproj` 4 条 `Compile Include`；`tools/validate_config.py` 的 Research 扫描改 `rglob`（文件下沉 `Research/SpaceProject/` 后原 `glob` 会漏扫，导致 `AerospaceActivityDef` 检查误报）。

### 工程：`validate_config.py` 新增三条静态闸门

- **类名存在性**（`validate_class_references`）：XML 的 `thingClass` / `Class=` / `driverClass` / `giverClass` / Def 元素名共 403 条，必须解析到 `Source/DMSNF` 里真实存在的 `namespace.type`。`Class="Type, Assembly"` 的程序集后缀会剥掉再校验。
- **贴图存在性**（`validate_texpaths`）：XML 的 `texPath` 与 C# 中 `"Things/…"` 字面量共 68 条，按 RimWorld 真实加载规则判定——`Graphic_Single` 查 `<path>.png`；`Graphic_Multi` 查方向图且缺方向会互镜像/回退（`Verse/Graphic_Multi.cs:71-140`）；`Graphic_Collection` 家族（`Graphic_StackCount` 等）按同名目录查（`Graphic_Collection.Init` 用 `ContentFinder.GetAllInFolder`）。原版与 DMS 核心模组的贴图走白名单放行。
- **研究台防回归**（`validate_space_research_bench`）：`DMSNF_ASP_*` 不得写 `SimpleResearchBench`，扫描全部配置 XML（不限 `Defs/Research/`），覆盖 13 个项目。
- 三条都做过故障注入：临时文件写坏类名 / 坏 texPath / `SimpleResearchBench`，脚本分别 exit 1；删除临时文件后全量恢复 `All DMSNF config validation checks passed`。

### 调整：重复试验的数据衰减放宽

- `repeatDataMultiplier` 0.5 → **0.65**（14 个活动全部）：化学试车重复收益从 60 / 30 / 15 … 变成 60 / 39 / 25 …，累计上限从 2× 首通提到约 2.86× 首通。原值在第二次就把投入产出砍半，撑不住试车台「3 小时工时 + 200 燃料 + 20 钢铁 + 1 零部件」的重复成本。

### 新增：试车整备耗材（钢 / 零部件）

- 每次试车额外消耗固定的钢铁与零部件：化学发动机试车 20 钢铁 + 1 零部件，电推进 25 + 1，热核 40 + 2。数值写在活动 Def 的 `steelCost` / `componentCost` 上，**不随装药缩放**（燃料才是跟装药走的推进剂）。
- 和工质一样是**搬进台体**的实物：同一条 Hauling 作业链（`WorkGiver_AerospaceRefuel` / `JobDriver_HaulFuelToTestStand`）缺什么搬什么，顺序工质 → 钢铁 → 零部件；搬齐才能点火，点火时清零。取消准备时三种物料都按堆掉回地面，试车中断/事故不退。窗口里的物料名一律取 Def 的 label（钢铁 / 零部件），不写简称。
- 窗口扩到 520×310，并新增悬停动效：鼠标压在哪一行试车类型上，那一行背景、描边与左侧竖条会插值高亮。
- `DMSNF_EngineWreck` 拆解不再返还 60 钢 + 1 零部件：`costList` 改为 2 块 `ChunkSlagSteel`（原版按 0.5 返还 → 拆出 1 块，熔炉 15 钢），残骸只是废铁。
- 脱落落地撒的钢渣从 4~8 块砍到 0~2 块：原版 `ExtractMetalFromSlag` 每块 15 钢，原来的量等于每次事故白送 60~120 钢。

### 重做：试车台分步准备、工质加注与三类事故

- 窗口改为一次只显示一个状态：选择试车类型 → 设定工质 → 等待加注 → 待点火 → 试车中。去掉流程条、步骤编号与全部说明性小字，说明只保留左上角一行。
- 工质不再存在建筑里：删掉 `CompRefuelable`，改由 `WorkGiver_AerospaceRefuel` + `JobDriver_HaulFuelToTestStand`（Hauling）把化合燃料搬到台体，装填时消耗真实物品。一趟取 min(缺口, 75, 堆叠上限)，装载工时 = 20 + 2 × 数量 tick。
- 装药倍率 0.50 到 2.00（0.05 一档）：数据 = 基础数据 × 倍率，工质 = `fuelCost` × 倍率。取消准备时已加注的工质按堆掉回地面。
- 操纵台新增「开始试车」gizmo：已选定 → 研究完成 → 台体 16 格无屋顶 → 工质加满，全部通过才开工。屋顶只在开始这一刻检查，运行期不检查。
- 新增三类事故：火灾（上限 40%）、爆炸（上限 10%）、脱落（上限 4%，装药 ≥1.90 才可能出现）。点火时掷一次，按类型延迟 1 到 25 秒兑现；事故中断试车，工质不退、不发数据。
- 脱落改为两段原版 skyfaller：`DMSNF_EngineSeparationFlight` 在台体处竖直离图（带尾焰与浓烟），1 秒后 `DMSNF_EngineWreckIncoming` 从空中砸向落点，砸穿可塌屋顶并生成可拆解的 `DMSNF_EngineWreck`。厚岩顶不砸、落点不选厚岩顶下。
- 左上角消息只承担状态迁移：加注完成、取消准备、事故信件。窗口开着时不发消息。
- 不保留旧存档兼容：删掉 `CompRefuelable` 后，老存档台内的化合燃料直接消失。

### 修复：试车台不 tick、贴图不切换

- `DMSNF_EngineTestStand` 补 `<tickerType>Normal</tickerType>`：`BuildingBase` 不设该字段，默认 `TickerType.Never`，导致 `Comp_AerospaceFacility.CompTick()` 从未执行——持续冒烟、注热与循环轰鸣全部失效，只剩点火/完成两次一次性爆发。
- `DMSNF_EngineTestStand` 补 `<drawerType>RealtimeOnly</drawerType>`：`BuildingBase` 默认 `MapMeshOnly`，建筑贴图被烘进 section 网格，试车开始/结束时没有 `MapMeshDirty`，空机座与发动机两张图不会切换；改为逐帧绘制后按 `Graphic` 即时切换。
- 修复闲置贴图偏移：`Building_EngineTestStand` 构造闲置图时补传 `def.graphicData`。此前闲置图拿不到 `drawOffset (0.023,0,0.5)`，切换时整台建筑往下跳 0.5 格。
- 控制台未进行试车时不再显示「进度 100%」，改显示「已连接：X（空闲）」；`Progress01` 在 `totalWork = 0` 时返回 1 是内部约定，不该给玩家看。

### 调整：试车特效窗口、时长与危害

- 特效与环境影响改为「研究员第一次动手后的前 5000 tick（2 游戏小时）」：窗口内浓烟、注热、灼伤、循环轰鸣；窗口结束后全部关停，研究员仍在控制台推进剩余工时。`fxStartTick` 写入存档，读档后窗口继续。
- 试车总工时重设：化学 7500 tick（3h）、电推进 10000 tick（4h）、热核 12500 tick（5h）；首通数据与重复倍率不变。
- 灼伤独立成 `testStandBurnRadius`（8 邻格含斜角），半径内满伤害并加视线判定，隔墙不再烧到人。
- 注热新增 `testStandHeatTargetTemperature`（120 °C）：朝目标推进、到顶即停，不会把小房间烧到上千度。
- 烟雾从"台体中心单点冒烟"改为从喷口出发的三层尾焰（尾焰 / 扬尘 / 上升烟柱），细节见下节。
- 控制台 north 面偏低的贴图偏移修正：`drawOffsetNorth` 的 z 从 `-0.416` 改为 `+0.378`，底边压回占地南沿。
- 燃料维持三种试车各 200 化合燃料（工质占位：三种发动机实际工质不同，后续按工质拆分时一并改 `fuelCost` 与 `fuelFilter`）。

### 调整：试车尾焰表现

- 新增 `FleckDef DMSNF_EngineExhaust` / `DMSNF_EngineSmoke`（`1.7/Defs/Effects/DMSNF_Flecks.xml`），开启原版默认关闭的 `collide`：粒子撞到 `FillCategory.Full` 的建筑（墙、关着的门）会原地停住淡出，不再穿墙；层级 `MoteOverhead`，画在台体贴图之上。
- 尾焰按"推进器喷射"重做：沿喷口轴线集中喷出，内层是高速窄锥的暖色射流，外层是稍慢的白色蒸汽，两层都朝屏幕下方走，不做径向扩散；粒子带 `collide`，撞墙停住。喷口位置按贴图实测取台体中心以南 0.75 格。
- 密度与速度：基准约 60 团/秒；内层 8~11 格/秒、尺寸 1.2~1.9，外层 3.5~5 格/秒、尺寸 2.2~3.2；喷口火焰沿轴线每秒约 7 个。点火爆发同时加大（闪光 6、火光 12、定向蒸汽 30）。
- 三个活动的烟色改为近白色（化学 0.93/0.95/0.97、电推进 0.9/0.94/1、热核 0.95/0.94/0.92）。
- 删除试车完成时的爆炸表现（`SpawnCompletionBurst` 及其音效），完成只留信/消息。

### 新增：火箭试车台与空天计划闭环

- 新增 `ThingDef DMSNF_EngineTestStand`（火箭试车台，4×4）：150 钢 + 2 零部件、2500 工作量、施工 4，研究 `DMSNF_ASP_RocketPropulsion` 解锁；自带 1000 化合燃料接口；双贴图 `EngineTestStand.png` / `EngineTestStand_Idle.png`（512×512，drawSize 5.818 / drawOffset (0.023,0,0.5)，外框 352×445px = 4 格宽，塔身向北溢出约 1.06 格）。
- 新增 `CompProperties_AerospaceFacility` / `Comp_AerospaceFacility`：发射台（`kind=LaunchPad`）与试车台（`kind=TestStand`）共用；试车台只承接 `source=TestStand` 的发动机试车，发射台只展示 `source=External` 的飞行任务。
- 新增 `JobDef` / `WorkGiverDef DMSNF_AerospaceOperation`：挂 Research 工作类型，研究员自动到**控制台**推进工作量；进度存在试车台 comp 上，吃饭/睡觉打断、换人、存读档后都能继续。
- 新增「空天计划」窗口：设施数据/记录/燃料、发动机试车开始与取消、发射台 PFL 活动状态、试验记录清单；开始前二次确认，取消不退燃料。
- 新增 DevMode 入口：航天数据 +1000、授予全部试验记录、清空状态；设施上另有“立即完成/加满燃料”开发 gizmo。
- 航天活动新增 `source`（TestStand/External）、`researchPrerequisite`、`fuelCost`、`workAmount`；飞行活动标记为 External，由 PFL/原版事件调用 `AerospaceProgramUtility.Notify*` 记录，`Notify*` 会拒绝前置研究未完成的提前上报。
- `tools/validate_config.py` 新增航天研究图/数据可达性校验。当前结论：DMSNF 试车台可独立完成 `DMSNF_ASP_SuborbitalSounding` 1 个门槛；其余 10 个门槛被 PFL/原版飞行事件阻塞（详见 [SpaceResearch_Program.md](Source/DMSNF/Docs/SpaceResearch_Program.md)）。

### 修复：空天研究台门槛

- 早期空天研究（`DMSNF_ASP_AtmosphericTestFlight`、`DMSNF_ASP_RocketPropulsion`、`DMSNF_ASP_SuborbitalSounding`）移除 `requiredResearchBuilding=SimpleResearchBench`。原版该字段是**精确匹配**，写基础台会让只有高级研究台（或模组研究台）的玩家无法开始；移除后任意 `Building_ResearchBench` 都可研究，符合原版早期研究的写法。
- 其余 10 个后期空天研究保留 `HiTechResearchBench`，继续要求高级研究台。

### 清理：更纯净的边疆（第一批，2026-11 清理批次）

- 删除毕兹（BZ）整条化武链：`HediffDef DMSNF_BZ_Poisoning`、毒气 `ThingDef DMSNF_BZ`、弹丸 `DMSNF_AnestheticGasShell`、`DamageDef DMSNF_BZ`，以及 `Biological.cs` 中的 `CompBiological` / `CompBiologicalWeaponization`。唯一发射器早已注释搁置，这条链已无任何入口。
- 删除皇家许可「额外带宽支援」（`DMSNF_AdditionalBandwidthSupport`）及其 hediff `DMS_Advancedbandwidthprotocol`，并清掉同文件内 3 条早先注释掉的旧 permit（无人机编队轰炸、轨道急促射/效力射）。
- 删除自建的火箭重建链（`JobDriver_RebuildRocket` / `WorkGiver_RebuildRocket` / `RocketRebuildCost` / `RocketRebuildFrameUtility` / `RocketRebuildResourceUtility` / `RocketReturnedRebuildPatch` / `DMSNFLaunchPadDefOf`，以及 Def `DMSNF_RebuildRocket`、`DMSNF_DesignateRebuildRocket`）。重建改由 PioneerFrameworkLite 的 `GroundAssembly` 承接。
- 删除第一级回收整链：`RocketBoosterReturnUtility`、`MapComponent_DMSNFRocketBoosterReturnScheduler`、3 个 `DMSNF_Building_CVxR_Returned` 回收舱、6 个 `*_Booster` 坠落物、发射台的返回触发与相关放置校验分支。回收改由 PFL 的 `CompReturnedBooster` / `RocketRecoveryDef` 负责；发射台与发射/离港特效保留。
- 删除改进型深钻井整条线：`ThingDef DMSNF_Improved_Deep_Drill`、`JobDef OperateImprovedDeepDrill`、`WorkGiverDef DrillImproved`、`CompImprovedDeepDrill`（含 CompProperties、DefOf、JobDriver、WorkGiver 四个源文件）与贴图 `Improved_Deepdrill.png`。自动深钻 `DMSNF_DeepDrill_Auto` 不受影响。
- 删除可折叠太阳能帆板整条线：`CompFoldableSolarArray` 与 `CompProperties_FoldableSolarArray`，以及 `DMSNF_Electricity.xml` 中 `<!-- 可折叠太阳能帆板 暂时搁置 -->` 整段注释块（两个 ThingDef + 两处 comp 引用，约 140 行）。8 张四向贴图当时暂留，后已删除（见「清理：删除无引用的可折叠太阳能帆板贴图」）。
- 同步清理中英文 `DMSNF_LaunchPad_Keys.xml` 中全部回收/重建文案（仅保留 4 条发射台放置校验 key），并重建 `Assemblies/DMSNF.dll`。
- 不提供旧存档兼容：已存在的回收舱、重建 designation、带宽 hediff 等会以 missing def 报错，本分支不做迁移。

### 清理：更纯净的边疆（第二批，2026-11 清理批次）

- 删除三条自 2026-03-28 起整段注释、从未加载的材料线：`ThingDef DMSNF_GPTS`（引力相变钢）、`ThingDef DMSNF_GravityWell_Module`（势阱模块），以及 `RecipeDef DMSNF_Make_GPTS` / `DMSNF_Make_GravityWell_Module` / `DMSNF_Make_Shield_Core`，共 282 行注释块。
- 删除仅被上述注释块引用的 `GPTS_icon.png` / `GWM_icon.png`。
- 护盾核心的本地生产入口不再恢复；物品 `BroadshieldCore` 仍由 DMS 核心模组提供。
- 顺带清理第一批遗留的过期文档：火箭机制文档正文、`TODO_Production` 的 `PR-002`、`RailAutomation` 的 FoldableSolarArray 记录、`Retrofit_Compatibility_Whitelist.txt` 的改良深钻井条目、`Implementation_Guide` 的 `Hediffs` 目录条目。

### 清理：更纯净的边疆（第三批，2026-11 清理批次）

- 火箭建造逻辑整体移交 PioneerFrameworkLite，DMSNF 侧全部删除：CV-3 / CV-1 移除 `designationCategory`、`costList`、`WorkToBuild`、研究/建造技能前置、`designationHotKey` 与 `placeWorkers`；删除 `PlaceWorker_NeedsFuelingPortPatches`、`ThingDefExtensions` 与中英 `DMSNF_LaunchPad_Keys.xml`（四条放置校验文案）。
- 重型线整线删除：ThingDef `DMSNF_Building_CV12R` / `CV8R` / `CV10R`，9 个 `*_CV12R/CV8R/CV10R` skyfaller（离港/入轨/落地），贴图 `SS_Rocket` / `NG_Rocket` / `CZ_Rocket` 与三张 `*ReturnCarbin`，以及对应的英文 DefInjected 与 `CenteredFuelingPortUtil` 重型判定。
- 保留：两座发射台（`DMSNF_LaunchpadS/L`）、居中燃料口补丁、发射/离港特效、CV-3 / CV-1 的发射数据（`CompTransporter` + `CompLaunchable_TransportPod` + skyfaller 引用）。
- 控制终端与质量加速器不动。
- 文档同步：README 特性行、`TODO_SpaceProject` 的 `SL-009`、火箭机制文档（12.1–12.4、12.6、12.7、14.1–14.2）与归档 CodeReview 分表（`archive/TODO_CodeReview.md`）的 `NF-8`。PFL 当时只更新文档，不接线。

### 改版：殖民办公室「特许采办」

- 将原「合约征购」更名为「特许采办」，网址路径改为 `cf://colony-office/chartered-procurement/`，中英文文案统一为特许采办 / 采办合约 / 采办官。
- 新增强调「特别调拨、非标准补给序列、封缄清单」的叙事与页面提示；采办套餐改为档案、认证机械件、自动机/火控湿件、特许军械、医疗保障等高价值专项物品，不再使用普通口粮、药品、织物、石材等通用补给。
- 新增 `DMSNF_CharteredProcurementPod`：复用 DMS 补给货柜的贴图、空投/离场特效与升降底座，但不进入 DMS 的 Quest 或任务池。
- 新增 `CompCharteredProcurementPod`，按 `ThingDef + 数量` 逐项核验封缄清单；自动装填只指派指定物品，任一数量不足均不能确认交付，同类物资不能替代。
- 移除旧的自定义货运穿梭机、着陆设计器与 `TransportShip` 状态；特许采办继续沿用现有 `GameComponent` 合约状态、地图绑定与三轨结算，不生成原生 Quest。
- 新增清单核验纯逻辑与单元测试，并同步 DefInjected 英文物品名。
- 特许采办货柜隐藏原版装载 Gizmo，仅保留「装填特许采办清单」自动指派；同时通过 Harmony 过滤装载候选，只显示封缄清单指定物品且排除殖民者，作为第三方入口防线。
- 恢复玩家手动指定投放点：新增 `Designator_CharteredProcurementPodDrop`，使用 3×3 安全落点校验，最终投放前再次复核目标地图库存。

### 构建：更新 RimWorld 1.7 依赖库

- 更新 `0Harmony` 到模组版本 3.0.5.0 / 程序集版本 3.0.0.0-rc.11。
- `Fortified`（`1.0.0+5a9b2b0`）改为外部前置、不内置：不再放入 `Libs/`、不进入 Git 或发布包；构建时由 `tools/sync-libs.ps1` 写入本机 `Fortified.local.props` 作外部引用。
- 更新 `Assembly-CSharp` 到 `1.7.9846.31964`；`UnityStubs` 为 `1.0.0+957eb954`，`Waylith` / `Waylith.UnityCompat` 为 `1.0.0+f624e02c`。
- 编译期参考 DLL 不入库，统一由 `tools/sync-libs.ps1` 从本机同步；`README_build.md` 同步记录版本与来源。

### 新增：空天计划研究页

- 新增原版研究标签页 `DMSNF_AerospaceProgramTab`，收纳 13 个 `DMSNF_ASP_*` 航天研究项目。
- 研究节点使用原版 `ResearchProjectDef`、研究台门槛、前置关系和研究图坐标；旧「航天运载技术」节点暂保留，后续单独迁移引用。
- `Odyssey` 现在作为硬依赖，R3 轨道运载要求 `OrbitalTech`。

### 修复：航天活动 Def 加载

- 将 `AerospaceActivityDef` 的 XML 根类型名和 DefInjected 目录改为完整类型名 `DMSNF.SpaceResearch.AerospaceActivityDef`，修复 RimWorld 无法解析自定义 Def 及研究项目试验记录引用的问题。

### 新增：航天数据与试验记录

- 新增存档级航天计划状态：全局航天数据池，以及按航天活动记录的完成次数。
- 新增 12 个专项试验活动与 2 个常规数据来源；首次完成给全额数据并生成试验记录，重复完成按 50% 递减返还数据。
- 11 个 `DMSNF_ASP_*` 研究项目加入航天数据和试验记录门槛。航天数据为达到即满足、不扣除的阈值。
- 原生研究页左侧详情显示当前/所需航天数据和所需试验记录；门槛不足时开始按钮显示锁定原因。
- 提供发射成功、入轨完成、再入成功、发动机试车完成、交会对接完成、深空任务完成六类事件入口，供后续任务系统调用。


### 新增：轨道自动化系统

- 无 AI 的轨道工作机械体「河姆渡」（`DMSNF_Mech_RailDrone`，空思考树、剥离机械师体系）
- 两层指令网格（主层字节 + 附加层 int）与配套建筑：轨道、装货站、卸货站、干活地板、充电节点、三种道岔（电量/清单/编号判据）、收料仓
- 三条派单路径：普通工作台 = 收料仓供料 + 原版配方 toil；Fortified 半自动台 = 它自己的 `StartBill`/`TickInterval`/`Finish` 账本；原版台 + 自动化改装 = 本 mod 的 `CompAutonomousWorkbench`
- 兼容补丁合集：未完成品创建者、仅限机械体台账、电量需求补挂、技能要求按固定技能等级判定
- 设计说明见 [`Source/DMSNF/Docs/RailAutomation.md`](Source/DMSNF/Docs/RailAutomation.md)

### 改善：轨道自动化界面

- 道岔配置窗口重做：三个出口各一行、**行标改成语义**（"电量低于设定值" / "清单内" / "编号更小"），右侧用五段选择器选方向；窗口高度改为按内容测算，消掉下半一百多像素的空白
- 收料仓进料过滤窗口重做：加表头三列（物品 / 已存 / 上限）、行分隔线、空列表提示，"移除"与"清空过滤"改用危险色
- 两个窗口都改用 `ColonialOfficeUIUtility` 的规范色板与控件助手（不自建配色）
- **判据输出号（0 / 1 / 2）不再出现在任何玩家可见处**：界面上按语义表达，检视面板也改成按语义列；`DMSNF_RailSwitch_Output` 键因此删除
- 道岔电量阈值加 −/+ 步进（无修饰 ±1、Shift ±10、Ctrl/Cmd ±5，到量程两端置灰）
- 仍未做：机体编号窗口的改造、gizmo 图标（那 5 个按钮目前显示原版洋红色"贴图缺失"占位）、地图内选中可视化、检视面板的朝向/作用格

### 修复：轨道自动化

- 修复普通工作台收尾时原版 `FinishRecipeAndStartStoringProduct` 可能创建 `HaulToCell`、把河姆渡带离轨道并卡在外面的问题：收尾期间临时按 `DropOnFloor` 处理，并在 `finally` 中精确还原 `storeMode` / `storeGroup`
- 修复多仓绑定重构后读档时 `1x1` 收料仓先于 `3x1` 工作台 spawn，`PruneBoundBenches` 误删尚未 spawn 工作台绑定、导致收料仓读档后显示未绑定的问题：反查表重建改到 `PostMapInit`
- 机械孕育账单 `Bill_Mech` 不再进入普通台派单路径


### 修复：殖民办公室合约征购与结算

- 征购库存改为按实际着陆地图复核；选址和生成采购船前单独检查落地图缺货，装货清单只收集落地图物资
- 自动装货按实际库存分组和 `MaxCount` 分配合同剩余需求，避免零装货、重复引用与跨组超量；自动离港配置应用到入队等待任务
- 生成采购船前复验合同身份与状态；存读档恢复采购船唯一 ID、目标地图、装货/待付款阶段，旧档缺字段安全缺省
- 新增 `ProcurementPayoutState`：冻结首次结算金额并持久化配额/白银/军事剩余余额；按已交付额补发，异常后停止自动重试，未结清时保留合同与地图，防止重复付款

### 修复：殖民办公室委托板、资格与支援

- 委托地图保留地图身份与层信息，拒绝失效原图；发布异常后停止自动重试并防止重复登记
- 委托板延迟首次填充、尊重合法空板刷新期限；刷新后恢复有效条目选择
- 支援派发在最终确认时复验工人/火力资格并阻止异常重复派发；校验地图与派发地图一致性
- 非法资格分支配置不再误放行；评定范围缓存按状态刷新；编队预览异常时恢复随机状态
- 污染倾倒委托限定 DMS 办公室来源并拒绝无效 DMS；季度审计固定经度并按当地日同步换季与配额
- 制造历史读档不再被空列表覆盖；运输舱只记录实际成功的发射；物资余额按稳定目录身份保存

### 修复与优化：殖民办公室界面

- 物资空投绑定并复验目标地图，取消选址时保留购物车快照
- 首页、合作支援、物资配给、资格公告、任务承接、殖民办公室壳层复用绘制/库存/资格缓存，减少重复测量与采样
- 修复暂停时资格选择动画计时、任务选中状态清理、页面透明度传递与绘制颜色恢复、长文本截断字符与标签边界
- 补充中英文界面文本

## [0.4.0] - 2026-10-13

### 迁移：RimWorld 1.7

- 构建目标从 `net48` 升级到 `net10.0`，引用程序集切换为 RimWorld 1.7 的 `Assembly-CSharp` / `UnityStubs` / `Waylith`（不再使用 Unity 拆分模块）
- Harmony 升级到 3.0.0.0，Fortified Feature Framework 升级到 1.7 版
- `About.xml` 支持版本改为 1.7，内容目录 `1.6/` 重命名为 `1.7/`，`LoadFolders.xml`、打包与校验脚本同步
- 修复 1.7 引用程序集可空性元数据引入的 18 处 CS86xx 警告；Mod 版本提升到 0.4.0

## [0.3.3] - 2026-09-30

### 新增：自动燃料钻井开工钻探期
- 自动燃料钻井建成后需要 100 钢铁钻探材料，材料到位后进入 3 游戏日钻探期；钻探期不产出燃料、不消耗钨钢。
- 钻探完成后恢复原有燃料产出循环，并重置首批产出倒计时。
- 新增 `DMSNF_DeliverDrillMaterial` Job / WorkGiver 及对应中英文翻译键。
- 对旧存档中的既有钻井不做特殊迁移处理，读档后会按新组件默认状态进入开工流程。

## [0.3.21] - 2026-09-18

### 工程化 / 规范化
- csproj 迁移至 SDK 风格，目标框架升级到 `net48`
- 启用 `Nullable`、确定性构建、`TreatWarningsAsErrors`（Release）
- 新增 GitHub Actions CI：
  - Debug / Release 构建
  - 确定性 Release 校验
  - 已提交 DLL 一致性校验
  - XML / DefOf / 翻译键 / LoadFolders 校验
- 新增 `global.json`、DLL 重建/校验脚本、`validate_config.py`
- 新增 README、CONTRIBUTING、LICENSE（GPL v3）
- 可空引用警告清理至 0
- 新增纯逻辑单元测试项目 `Source/DMSNF.Tests`
- 新增 `.editorconfig` 与测试项目 `dotnet format` 门禁
- 新增发布检查清单与 release 工作流

### 本地化
- 补齐 16 个英文翻译键

### 修复
- 移除 `LoadFolders.xml` 中失效的 `1.6/Royalty` 路径
- 修复季度最后一天提前判违约，导致征购合约无法在季末完成交付与离图结算的问题
- 修复跨季后上一季度违约状态误判为当前季度暂停，导致季度配额发放与周期补货被跳过的问题
- 修复季度首日违约惩罚与季度配额发放顺序竞争，导致新季度配额被违约扣款抵消的问题
- 修复火力支援取消选点仍扣除配额与冷却的问题
- 修复征购收益预览与实际结算取整/军事保底不一致的问题
- 加固征购合同生成数量下限，避免调量到 0 或负数
- 修复物资空投取消选址后购物车丢失与订单残留的问题
- 修复征购物资表未显示已交付/需求进度的问题
- 修复 CPCB 评定范围为空时仍可通过评定的问题
- 将征购收益比例调整改为确定性取整，避免消耗全局随机序列
- 修复征购套餐目录条目在重复 thingDef 下可能反查串位的问题
- 限制 CPCB 制作/运输仓发射记录只统计玩家派系行为

## [0.3.1]

### 既有版本
- 当前发布版本：0.3.1
- 具体历史改动请参见 Git 提交记录。
