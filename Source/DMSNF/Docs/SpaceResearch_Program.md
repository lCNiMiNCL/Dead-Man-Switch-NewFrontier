# 空天计划（SpaceResearch）机制与边界

本文记录 `feat/space-project-research` 分支实装后的「数据—试验记录—研究门槛」闭环，以及仍然缺口的环节。数值与 Def 名以 `1.7/Defs/Research/DMSNF_AerospaceActivities.xml` 和 `DMSNF_SpaceResearchProjects.xml` 为准。

## 1. 设施与分工

| 设施 | Def | 职责 | 可开始的活动 |
|---|---|---|---|
| 火箭试车台 | `DMSNF_EngineTestStand` | 发动机静态点火 | `source=TestStand`（化学/电推进/热核试车） |
| 小型/大型发射台 | `DMSNF_LaunchpadS/L` | 飞行任务展示与 PFL 事件记录 | 无（`source=External` 只读展示） |

- 试车台：4×3（`size (4,3)`；`drawSize 6.024`、`drawOffset z 1.241`，底座 340px = 4 格宽 + 南锚），150 钢 + 2 零部件，2500 工作量，施工 4，研究 `DMSNF_ASP_RocketPropulsion` 解锁；自带 1000 化合燃料接口。
- 两座发射台与试车台共用 `CompProperties_AerospaceFacility` / `Comp_AerospaceFacility`，用 `kind` 区分：
  - `kind=TestStand`：窗口只列发动机试车，可以开始；
  - `kind=LaunchPad`：窗口只列飞行任务，显示“等待 PFL 发射事件”，没有开始按钮。
- 工作链：`WorkGiver_AerospaceOperation`（Research 工作类型，priority 90）派研究员 → `JobDriver_AerospaceOperation` 走到设施旁 → 按 `ResearchSpeed` 扣 `workLeft` → 完成时 `Comp_AerospaceFacility.Complete()` 发数据/记录。
- 工作量存在设施 comp 上，小人吃饭/睡觉打断、换人、存读档后都能继续；没有研究员时任务等待，不会失败。

## 2. 活动表

| 活动 | source | 前置研究 | 燃料 | 工作量（100% 速度） | 首次数据 | 记录 |
|---|---|---|---|---|---|---|
| 大气层试飞 | External | `ASP_AtmosphericTestFlight` | — | — | 60 | ✓ |
| 化学发动机试车 | TestStand | `ASP_RocketPropulsion` | 100 | 6000（约 2.5h） | 60 | ✓ |
| 探空火箭试射 | External | `ASP_SuborbitalSounding` | — | — | 150 | ✓ |
| 入轨与部署试验 | External | `ASP_OrbitalLaunch` | — | — | 100 | ✓ |
| 在轨载荷标定试验 | External | `ASP_OrbitalLaunch` | — | — | 100 | ✓ |
| 大气再入与热防护试验 | External | `ASP_OrbitalLaunch` | — | — | 180 | ✓ |
| 交会对接试验 | External | `ASP_SatellitePlatform` | — | — | 120 | ✓ |
| 电推进试车 | TestStand | `ASP_OrbitalCommsNavigation` | 400 | 24000（约 10h） | 180 | ✓ |
| 重型发射 | External | `ASP_OrbitalLogisticsHabitation` | — | — | 250 | ✓ |
| 轨道组装试验 | External | `ASP_OrbitalLogisticsHabitation` | — | — | 150 | ✓ |
| 热核发动机试车 | TestStand | `ASP_HeavyLiftOrbitalAssembly` | 800 | 48000（约 20h） | 350 | ✓ |
| 深空任务试验 | External | `ASP_NuclearThermalPropulsion` | — | — | 500 | ✓ |
| 常规航天任务 | External | `ASP_OrbitalLaunch` | — | — | 20 | ✗ |
| 穿梭机飞行 | External | `ASP_SuborbitalSounding` | — | — | 30 | ✗ |

- `TestStand` 活动的 `researchPrerequisite` 必须是它所服务门槛的**严格祖先**，否则会“研究需要记录、记录又需要研究”死锁；`tools/validate_config.py` 会检查。
- `External` 活动不配置燃料/工作量；它们由 PFL 或原版飞行事件调用 `AerospaceProgramUtility.Notify*` 记录。

## 3. 研究门槛现状（11 个带航天要求的项目）

| 门槛 | 要求 | 试车台独立可完成 | 阻塞点 |
|---|---|---|---|
| `ASP_SuborbitalSounding` | 60 数据 + 化学试车记录 | ✅ | — |
| `ASP_OrbitalLaunch` | 150 数据 + 探空试射记录 | ❌ | PFL 探空火箭发射 |
| `ASP_ReentryThermalProtection` | 180 + 大气试飞 + 入轨部署 | ❌ | PFL 飞行事件 |
| `ASP_SatellitePlatform` | 100 + 入轨部署 | ❌ | PFL 入轨事件 |
| `ASP_OrbitalCommsNavigation` | 80 + 入轨部署 | ❌ | PFL 入轨事件 |
| `ASP_OrbitalSensingScience` | 100 + 大气试飞 + 载荷标定 | ❌ | PFL 飞行/在轨事件 |
| `ASP_OrbitalLogisticsHabitation` | 120 + 交会对接 | ❌ | PFL 交会事件 |
| `ASP_ElectricPropulsion` | 180 + 电推进试车 | ❌ | 前置 `OrbitalCommsNavigation` 被 PFL 阻塞 |
| `ASP_HeavyLiftOrbitalAssembly` | 250 + 重型发射 + 轨道组装 + 再入试验 | ❌ | PFL 飞行/组装事件 |
| `ASP_NuclearThermalPropulsion` | 350 + 热核试车 | ❌ | 前置 `HeavyLiftOrbitalAssembly` 被 PFL 阻塞 |
| `ASP_DeepSpaceOperations` | 500 + 深空任务 | ❌ | PFL 深空事件 |

结论：**DMSNF 试车台只能独立完成 `SuborbitalSounding` 这 1 个门槛**；其余 10 个门槛要等 PFL 飞行事件。`validate_config.py` 会打印同样的 1/11 报告。

## 4. PFL 接口边界

DMSNF 不实现火箭建造、回收、重建、发射或入轨；这些由 PioneerFrameworkLite（PFL）负责。DMSNF 只提供记录入口：

```csharp
AerospaceProgramUtility.NotifyLaunchSuccess(activity);
AerospaceProgramUtility.NotifyOrbitInsertion(activity);
AerospaceProgramUtility.NotifyReentrySuccess(activity);
AerospaceProgramUtility.NotifyRendezvousDockingComplete(activity);
AerospaceProgramUtility.NotifyDeepSpaceMissionComplete(activity);
AerospaceProgramUtility.NotifyRoutineSpaceOperation(activity);
AerospaceProgramUtility.NotifyShuttleFlight(activity);
```

约定：

1. PFL 在**确认成功**（不是开始、不是失败/取消）后调用；入轨/再入/交会/组装/深空按 PFL 自己的成功判定。
2. 传入的活动 Def 必须与该事件的 `trigger` 一致（例如探空试射传 `DMSNF_Activity_SoundingRocketLaunch`）。
3. `Notify*` 会检查活动的前置研究是否完成；未完成时忽略并打一条 `Log.WarningOnce`，避免真实发射绕过研究门槛。
4. 数据/记录进入全局 `GameComponent_DMSNFAerospaceProgram`，与研究页门槛共享。
5. DMSNF 不追踪 PFL 的飞行物体；入轨记录在 PFL 报告成功时判定，不在 DMSNF 侧等待到达。

当前 PFL 的 `LaunchTransitService` / `RocketLaunchManager` 还没有调用这些入口；这是 `SP-003` 的内容。

## 5. 存档兼容

- 发射台新增 `Comp_AerospaceFacility`：`ThingWithComps.ExposeData` 读档时 `InitializeComps()` 按当前 Def 重建 comps，旧存档自动获得，无需迁移。
- comp 状态（`activeActivity` / `workLeft` / `totalWork`）随设施保存；Def 被删则清空。
- 试车台是新 ThingDef，旧存档没有该建筑；研究解锁后即可建造。
- 活动 Def 的新字段是 Def 数据，不进存档；Def 名未改名/删除。
- 进行中的研究员 Job 由游戏自身保存；读档后 comp 工作量与 Job 目标继续。

## 6. 开发者入口

- Debug actions（`DMSNF` 分类）：航天数据 +1000、授予全部试验记录、清空航天计划状态。
- 设施 DevMode gizmo：立即完成当前试验、加满燃料。

## 7. 手动验收清单

1. 研究 `火箭推进` → 建火箭试车台 → 加化合燃料。
2. 选中试车台 →「空天计划」→ 化学发动机试车 → 确认；燃料 -100，窗口显示进行中。
3. 有「研究」工作的小人自动来试车台；进度条推进；draft/吃饭打断后回来继续。
4. 中途存读档，进度保留。
5. 完成：+60 航天数据 + 化学试车记录；首次给信，重复给消息。
6. 研究页 `亚轨道探空技术` 的 60 数据 + 记录已满足，可以开始研究。
7. 重复化学试车：+30 数据，不重复给记录。
8. 发射台窗口只显示飞行任务与“等待 PFL 发射事件”，没有开始按钮。
9. Debug actions 与设施 dev gizmo 正常。

## 8. 仍未闭环的环节（缺口清单）

1. **PFL 飞行事件未接**：`AerospaceProgramUtility.Notify*` 全仓库仍无调用者；`SP_003`。
2. **探空火箭内容缺失**：DMSNF 没有探空火箭 ThingDef/发射；用户明确要求由 PFL 提供。
3. **重型火箭缺失**：`NF-8` 已删除 CV-12/CV-8/CV-10；重型发射/轨道组装需要 PFL 内容。
4. **入轨/再入/交会/深空内容缺失**：没有轨道地图、空间站、对接或深空任务系统；这些记录目前只能由 PFL 事件产生。
5. **电推进/热核试车不可达**：试车台支持这两个活动，但其前置研究 `OrbitalCommsNavigation` / `HeavyLiftOrbitalAssembly` 被 PFL 阻塞；当前只有化学试车能实际玩到。
6. **研究项目缺少实际解锁物**：13 个 `ASP_*` 项目里，只有 `RocketPropulsion` 解锁试车台；其余项目目前只作为彼此的前置/门槛，没有建筑、物品或能力奖励。
7. **载荷 Recipe 缺失**（`SL-002`）：载荷物品有 Def，没有生产入口；在轨载荷标定/轨道组装缺少载荷来源。
8. **轨道终端/空间站缺失**（`SL-001`/`SL-006`）：控制终端仍是轨道自动化（Rail）的终端，不是空天计划终端。
9. **发射台窗口目前是只读仪表盘**：在 PFL 接入前，发射台看不到可开始的活动，只能看记录状态。
10. **没有自动化实机测试**：WorkGiver/JobDriver/窗口只能手动验收；纯逻辑规则已有 102 条单测。
11. **数值未实测**：试车台造价、燃料、工作量、60 数据首门槛的节奏都没有实机验证。
12. **双入口研究门槛**：试车台走新树 `ASP_RocketPropulsion`，飞行任务仍走旧 `DMSNF_Space_Launch_Technology` + 发射台；两套研究入口的关系需要在 PFL 接入时再收束。
13. **试验没有失败/风险/演出**：目前只有完成时的信/消息；没有点火失败、爆炸、受伤、持续音效或试车台特效。
14. **英文覆盖不完整**：新增的试车台/Job/WorkGiver/窗口已中英同步；既有发射台/火箭标签原本就没有英文 DefInjected（历史遗留）。

## 9. 验证

```powershell
python tools/validate_config.py
dotnet build Source/DMSNF/DMSNF.csproj --configuration Release
dotnet test Source/DMSNF.Tests/DMSNF.Tests.csproj --configuration Release
powershell -ExecutionPolicy Bypass -File tools/rebuild-dll.ps1
powershell -ExecutionPolicy Bypass -File tools/check-committed-dll.ps1
powershell -ExecutionPolicy Bypass -File tools/verify-all.ps1
powershell -ExecutionPolicy Bypass -File tools/verify-deterministic.ps1
git -c core.whitespace=cr-at-eol diff --check
```

当前基线：102 单测通过；100 XML / 255 defs / 1044 Keyed / 246 DefInjected；DLL `9645A1ED…`（以 `check-committed-dll.ps1` 输出为准）。
