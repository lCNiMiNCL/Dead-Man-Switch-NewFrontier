# RimWorld 运输舱（Transport Pod）实现机制

本文面向模组与 C# 扩展开发：前半概括原版 **运输舱建筑（`ThingDef`：`TransportPod`）** 从建造、装载、发射到落地的数据流与关键类型；**第 5 节** 说明 **穿梭机（Shuttle）** 与运输舱的共用与分叉；**第 12 节** 说明 **DMSNF** 在 `Source/DMSNF/SpaceLaunch` 中如何在同一套机制上实现自定义发射台、居中燃料口、助推器重建、**发射/离港视觉特效**（**12.9 节**），以及 **`DMSNF_RocketSkyfallers.xml`** 中的离港/入轨轨迹与贴图（**12.8 节**）。叙述以 **1.6 / 当前主线逻辑** 为准。

---

## 1. 架构总览

运输舱在地图上是一个 **`Building`**（无专用 `thingClass` 子类），行为由两个核心 **`ThingComp`** 驱动：

| 组件 | 类型 | 作用 |
|------|------|------|
| `CompProperties_Transporter` | `CompTransporter` | 舱内 `ThingOwner`、编组 ID、装载清单、质量上限、发射前 UI（与 `Dialog_LoadTransporters` 等协作） |
| `CompProperties_Launchable_TransportPod` | `CompLaunchable_TransportPod` | 继承 `CompLaunchable`：世界目标选择、射程与燃料校验、实际 **`TryLaunch`** |

发射台 **`PodLauncher`** 提供 **`CompRefuelable`**（化学燃料）与 **`building.hasFuelingPort`**；运输舱通过 **`FuelingPortUtility`** 解析“邻接燃料口”上的可加油组件，**不在运输舱本体上存油**。

```
[PodLauncher + CompRefuelable]  ←── 燃料读取
        ↑ 邻接燃料格
[TransportPod Building]
  ├─ CompTransporter（货物、编组）
  └─ CompLaunchable_TransportPod（发射、射程）
```

**穿梭机**在 Def 上通常额外带 **`CompProperties_Shuttle`**（`CompShuttle`），并常与 **`TransportShipDef` / `TransportShip`** 任务队列配合；**玩家可飞往世界的穿梭机**（如 Odyssey **`PassengerShuttle`**）还会带 **`CompProperties_Launchable`**（基类，非 `TransportPod` 子类）与本体 **`CompRefuelable`**。帝国任务用 **`Shuttle`**（`Core`）ThingDef **没有** `CompLaunchable`，离图多走 **`ShipJob_FlyAway`**（见第 5 节）。

---

## 2. Def 层要点（`Core/Defs/ThingDefs_Buildings/Buildings_Misc.xml`）

- **`TransportPod`**
  - `comps`：`CompProperties_Transporter` + `CompProperties_Launchable_TransportPod`
  - `CompProperties_Launchable_TransportPod` 通常只指定 **`skyfallerLeaving`**（默认链上为 `DropPodLeaving`）
  - `placeWorkers`：`PlaceWorker_NeedsFuelingPort`、`PlaceWorker_NotUnderRoof`
  - `inspectorTabs`：`ITab_ContentsTransporter`

- **`CompProperties_Launchable`（基类，XML 中常通过子类出现）**
  - **`fuelPerTile`**：每格世界行程消耗的燃料比例相关基数（默认约 `2.25`）
  - **`minFuelCost`**：低于则射程为 0
  - **`fixedLaunchDistanceMax`**：`-1` 表示不按此字段封顶；古代舱等可设为正数以限制最大格数
  - **`skyfallerLeaving`**：升空用 **`ThingDef`**（`FlyShipLeaving` 等）
  - **`activeTransporterDef`**：未指定时用 **`ThingDefOf.ActiveDropPod`**，用于承载飞行中的货物快照
  - **`worldObjectDef`**：未指定时用 **`WorldObjectDefOf.TravellingTransporters`**

- **`CompProperties_Launchable_TransportPod`**
  - **`requiresFuelingPort`**：默认 `true`；若为 `false`，`CompLaunchable_TransportPod` 将 **`MaxFuelLevel` 视为无穷**、燃料相关限制按无穷处理（古代不可加油类玩法）

- **`CompProperties_Transporter`**
  - **`massCapacity`**：舱内容物质量上限（kg），默认 `150`
  - **`shouldTickContents`**：默认 `true`，舱内执行完整 `innerContainer.DoTick()`
  - **`restEffectiveness`**：仅在 **`shouldTickContents == false`** 时参与 `Need_Rest.TickResting`；默认运输舱为 `true`，故原版 XML 中的 `0.8` **通常不生效**

---

## 3. 燃料与射程（`CompLaunchable` / `CompLaunchable_TransportPod`）

### 3.1 运输舱的 `Refuelable` 来自发射台

`CompLaunchable_TransportPod` 重写：

- **`FuelingPortSource`**：`FuelingPortUtility.FuelingPortGiverAtFuelingPortCell(parent.Position, map)` 上的 **`CompRefuelable`**
- **`Refuelable` / `FuelLevel` / `MaxFuelLevel`**：均委托给上述发射台组件（未连接则为 0 或无法发射）

**编组发射**时要求同组每一枚运输舱对应的 `CompLaunchable_TransportPod` 都 **`ConnectedToFuelingPort`**，否则 `CanLaunch` 拒绝（文案键如 `CommandLaunchGroupFailNotConnectedToFuelingPort`）。

### 3.2 射程计算（概念）

`MaxLaunchDistanceAtFuelLevel` 在燃料不足 `minFuelCost` 时返回 0；否则用 **`floor(fuel / (fuelPerTile * layer.Def.rangeDistanceFactor))`** 得到可飞“格数”上限，再与 **`fixedLaunchDistanceMax`**（若 ≥ 0）取较小值。多层世界（如 Odyssey）通过 **`PlanetLayer`** 的 **`rangeDistanceFactor`** 缩放。

**实际发射**时：

1. `TraversalDistanceBetween` 计算起点 **`PlanetTile`** 到目标 **`PlanetTile`** 的行程长度（可 `canTraverseLayers`）。
2. 与 **`MaxLaunchDistanceAtFuelLevel(MinFuelLevelInGroup, destinationLayer)`** 比较；`MinFuelLevelInGroup` 取编组内最不利燃料。
3. 每枚舱从各自 **`Launchable.Refuelable`** **`ConsumeFuel(amount)`**，其中 `amount = max(FuelNeededToLaunchAtDist(...), 1f)`，保证至少消耗 1 单位逻辑燃料。

---

## 4. 发射瞬间：`TryLaunch`（`CompLaunchable`）

对编组内每个 `CompTransporter`：

1. 从关联的 **`Refuelable`** 扣除燃料（运输舱即发射台）。
2. **`ThingMaker.MakeThing(Props.activeTransporterDef ?? ActiveDropPod)`** 得到 **`ActiveTransporter`**。
3. 将 **`innerContainer`** 转入 **`activeTransporter.Contents.innerContainer`**，并设置 **`sentTransporterDef`** 为原建筑 **`parent.def`**。
4. **`SkyfallerMaker.MakeSkyfaller(skyfallerLeaving ?? DropPodLeaving, activeTransporter)`** 得到 **`FlyShipLeaving`**，写入 **`groupID`、`destinationTile`、`arrivalAction`、`worldObjectDef`**。
5. **若非穿梭机**：**`CleanUpLoadingVars(map)`** 后 **`parent.Destroy()`** —— 地图上的运输舱建筑消失。**若带 `CompShuttle`**：不执行本步，不销毁建筑，仅 **`SetShuttle(parent)`**（见第 5 节）。
6. **`GenSpawn.Spawn(flyShipLeaving, position, map)`** 在原格生成升空实体。
7. 若燃料建筑实现 **`INotifyLaunchableLaunch`**，调用 **`Notify_LaunchableLaunched(compTransporter.Launchable)`**。

要点：**运输舱建筑不是“飞走”，而是被销毁**；飞行阶段由 **Skyfaller + 世界物体** 接力。  
**回调顺序**：上述第 7 步发生在第 5 步 **`Destroy(parent)`** 之后；回调参数仍是离陆舱的 **`CompLaunchable`**，但 **`parent` 已销毁**。实现 **`Notify_LaunchableLaunched` 时禁止再访问 `launchable.Refuelable`**（会经 **`FuelingPortSource` → `FuelingPortGiverAtFuelingPortCell`** 解析，易在 **`parent.Map == null`** 时 **NRE**）。原版已用发射前缓存的 **`refuelable.parent`** 判定通知对象，回调内只需信任「能收到通知即为本建筑供油」。

### 4.1 飞离地图：视觉轨迹如何设定（与真实航程的关系）

**与第 6 节的区别**：世界地图上 **`TravellingTransporters`**（及穿梭机对应的 **`WorldObjectDef`**，如 **`TravelingShuttle` / `PassengerShuttle`**）按起点与终点在球面上插值推进，这才是**游戏规则上的航程**。地图上玩家看到的**升空动画**由 **`Skyfaller`** 驱动（运输舱为 **`FlyShipLeaving` + `ThingDef` `DropPodLeaving`**），**不根据目的地世界格计算航向**：倾斜角在生成时确定（默认约 **-33.7°**），整体是固定方向的演出，与目标方位无关。

**`DropPodLeaving`（`Core`：`Defs/Core/ThingDefs_Misc/Ethereal_Skyfallers.xml`）要点**：

- **`thingClass`**：`FlyShipLeaving`（见 `Source/RimWorld/FlyShipLeaving.cs`）。
- **`skyfaller`**：**`movementType`** 为 **`Decelerate`**；**`reversed`** 为 **`true`**（时间轴与入港下落相反：每 Tick 递增 `ticksToImpact`，而非递减）。
- **`ticksToImpactRange`**：**-40～-15**（随机起始）。绘制侧 **`SkyfallerDrawPosUtility.DrawPos_Decelerate`** 会执行 **`ticksToImpact = max(ticksToImpact, 0)`**，故在计数仍为负的初期 **水平偏移距离为 0**，视觉上近似**先在发射格上方/原位再沿固定方向飘远**。
- 未在 XML 中写 **`speed`** 时，沿用 **`SkyfallerProperties`** 默认 **`speed = 1f`**。另可用 **`speedCurve`、`angleCurve`、`xPositionCurve` / `zPositionCurve`、`rotationCurve`、`flightFlippedHorizontally`** 等在 Def 层微调轨迹与朝向。

**屏幕位置公式**（`Skyfaller.DrawPos` → **`SkyfallerDrawPosUtility.DrawPos_Decelerate`**）：

1. 令 `t = max(ticksToImpact, 0)`。
2. `dist = t² × 0.00721 × CurrentSpeed`，其中 **`CurrentSpeed`** 为 `speed`（或 `speedCurve.Evaluate(TimeInAnimation) × speed`）。
3. 绘制中心 = 建筑格 **`base.DrawPos`** + **`Vector3Utility.FromAngleFlat(angle - 90°) × dist`**，并可叠加水平翻转与 **`CompSkyfallerRandomizeDirection`** 的偏移。

**`TimeInAnimation`**（`Skyfaller`）：在 **`reversed == true`** 时为 **`ticksToImpact / LeaveMapAfterTicks`**，供曲线采样。 **`LeaveMapAfterTicks`** 在未通过 `ticksToDiscard` 等设为有效正历时默认为 **220**（`ticksToDiscard <= 0` 时走默认值）。

**离开地图**：`Skyfaller.Tick` 在 **`reversed`** 分支中当 **`ticksToImpact >= LeaveMapAfterTicks`** 且尚未离图时调用 **`LeaveMap()`**；**`FlyShipLeaving.LeaveMap`** 再创建世界航行物体、汇总同编组 **`FlyShipLeaving`** 的 **`ActiveTransporter`** 载荷，并销毁升空实体（见第 6 节）。

**模组含义**：替换 **`skyfallerLeaving`** 时，升空轨迹由新 Def 的 **`skyfaller`** 与上述工具方法决定。若需要**朝向真实世界目标**的离图动画，原版 **`CompLaunchable.TryLaunch`** **不会**写入目的地方向，需在自定义 **`Skyfaller` / `ThingComp`** 或 Harmony 绘制逻辑中自行设置 **`angle`** 或位置曲线。

---

## 5. 穿梭机（Shuttle）：`CompShuttle`、运输船任务与两条「离图」路径

穿梭机与运输舱**共用** `CompTransporter`（装载 UI、`groupID`、`Dialog_LoadTransporters`、`Lord` 等），并在有世界飞行需求时同样经过 **`FlyShipLeaving` → 世界物体 → 到达行为**。与运输舱的差异集中在：**`CompShuttle`**、**`TransportShip`**、**编组只能是单机**、以及 **离图时是否销毁地图上的建筑**。

### 5.1 Def 与组件组合

| 类型 | 典型 Def / 说明 |
|------|-----------------|
| **帝国穿梭机** | `Core` **`Shuttle`**：`CompProperties_Shuttle`（**无 `shipDef`**）+ `CompProperties_Transporter`（**`max1PerGroup`** 等）。**无 `CompLaunchable`**，玩家从地图飞往他处通常不走路径 A，而由 **`TransportShip`** 的 **`ShipJob_FlyAway`** 等在任务/许可逻辑里触发（路径 B）。 |
| **客运穿梭机（Odyssey）** | **`PassengerShuttle`**：`CompProperties_Shuttle` + **`shipDef`**（`Ship_PassengerShuttle`）+ **`CompProperties_Launchable`** + **`CompProperties_Refuelable`**（化合燃料在**本体**）+ `CompTransporter`。既有 **玩家选世界格发射**（路径 A），也有 **`TransportShip`** 入港/离港演出（路径 B）。 |
| **`CompProperties_Shuttle`** | 仅 **`TransportShipDef shipDef`** 可选；`shipDef == null` 时不会在 `PostSpawnSetup` 里自动 `MakeTransportShip`（帝国地面穿梭机常如此，船实例由许可/任务在运行时挂上）。 |

### 5.2 「这是穿梭机」在代码里的判定

- **`DropPodUtility.IsShuttle` / `AsShuttle`**：当前编组 **`TransportersInGroup` 恰好 1 个** `CompTransporter` 且 **`parent.GetComp<CompShuttle>() != null`**。用于装载对话框、部分 UI 与选项分支。
- **`CompLaunchable`**：`private CompShuttle Shuttle => parent.GetComp<CompShuttle>()`；若存在，**额外**将 **`Shuttle.CanLaunch`** 并入发射可行性（飞行员、天气、`GameCondition` 等，见下）。

### 5.3 `CompShuttle` 职责摘要

- **`TransportShip shipParent`**：在 **`TransportShipMaker.MakeTransportShip`** 或 **`CompShuttle.PostSpawnSetup`**（`shipDef != null` 且非读档初始化）中绑定；**`shipParent.GetJobGizmos()`** 会通过 **`CompGetGizmosExtra`** 显示在穿梭机建筑上（卸载、飞往某处等，取决于当前 **`ShipJob`**）。
- **任务/许可约束**：**`requiredPawns` / `requiredItems` / `requiredColonistCount` / `requireAllColonistsOnMap`** 等由 **`QuestNode_GenerateShuttle`**、各类 **`QuestPart_*Shuttle*`**、**`RoyalTitlePermitWorker_CallShuttle`** 等在运行时写入；**`AllRequiredThingsLoaded`** 供任务与 **`ShipJob_FlyAway`** 判断是否可以离港。
- **装载过滤**：**`IsAllowed` / `IsAllowedNow`** 控制谁/何物可进舱（殖民者、囚犯、奴隶、儿童、**`permitShuttle`** 宽松模式、**`playerShuttle`** 时近乎全放行等）；**`maxColonistCount`** 会把已在舱内及已排队 **`JobDriver_EnterTransporter`** 的人数算入上限。
- **飞行员**：对 **`Props.shipDef == null` 或 `playerShuttle`** 的生成体，**`CanLaunch`** 要求地图上存在 **`HasPilot`**（自由殖民者、未禁用驾驶、`PilotingAbility` > 0.1）；非玩家穿梭 **`shipDef != null && !playerShuttle`** 的任务机则主要检查是否已 **`LoadingInProgressOrReadyToLaunch`**。另会拦截 **`WeatherDef.preventsShuttleLaunch`** 与 **`GameCondition.def.preventShuttleLaunch`**。
- **自动装载**：**`Autoload`** 开关与 **`CheckAutoload`**（周期 Tick）在可自动满足「必装清单」时往 **`leftToLoad`** 填目标并协调 **`Lord`**。
- **离图信号**：**`SendLaunchedSignals`** 向 **`questTags`** 发送 **`SentSatisfied` / `SentUnsatisfied`** 及额外殖民者相关信号；**`ShipJob_FlyAway.TryStart`** 在离图前调用它。

### 5.4 路径 A：`CompLaunchable.TryLaunch`（与第 4 节同一入口）

当建筑上存在 **`CompLaunchable`**（客运穿梭机为基类 **`CompProperties_Launchable`**，燃料用本体 **`CompRefuelable`**，**不是** `CompLaunchable_TransportPod`）时，与运输舱共用 **`TryLaunch`**，区别在分支（`Source/RimWorld/CompLaunchable.cs`）：

- **`activeTransporter.Contents.SetShuttle(compTransporter.parent)`** 把**穿梭机 Thing 引用**记入 **`ActiveTransporterInfo`**（便于落地后还原为同一艘船而非仅货物舱）。
- **不调用** **`CleanUpLoadingVars`**、**不** **`Destroy(parent)`**：地图上的穿梭机建筑保留（与运输舱「发射即销毁」不同）。**`CompShuttle.CleanUpLoadingVars`**（如关闭 **`autoload`**）存在于类型中，但**不在**此 `if (HasComp<CompShuttle>)` 分支内由 `TryLaunch` 自动调用。

之后同样 **`GenSpawn.Spawn(FlyShipLeaving, ...)`**，世界阶段仍由 **`worldObjectDef`**（客运机为 **`PassengerShuttle`** 等）与 **`TransportersArrivalAction`** 决定。

### 5.5 路径 B：`ShipJob_FlyAway`（`TransportShip`）

**不依赖**建筑上是否有 **`CompLaunchable`**。`Source/RimWorld/ShipJob_FlyAway.cs` 在 **`TryStart`** 中：

- 若 **`!AllRequiredThingsLoaded`** 且需卸货，可插入 **`ShipJob_Unload`**；
- **`SendLaunchedSignals`**，构造 **`ActiveTransporter`**，转移 **`TransporterComp`** 内货物，**`shipThing.DeSpawn()`**（非 `Destroy`，除非后续任务逻辑销毁）；
- **`SkyfallerMaker.MakeSkyfaller(transportShip.def.leavingSkyfaller, activeTransporter)`**（如帝国 **`ShuttleLeaving`**、客运 **`PassengerShuttleLeaving`**），并同样 **`SetShuttle`**；
- 若 **`destinationTile`** 无效，可设 **`createWorldObject = false`**，用于任务里「飞走消失」且不生成世界航行物。

与路径 A 并列存在：帝国许可 **`CallShuttle`** 落地后给 **`TransportShip`** 排队 **`WaitForever` → `Unload_Destination` → `FlyAway`**；任务脚本亦大量依赖 **`TransportShip`** + **`ShipJob_*`**。

### 5.6 世界物体与到达

- 帝国 **`TransportShipDefOf.Ship_Shuttle`** 使用 **`TravelingShuttle`**（`Royalty` **`WorldObjectDef`**）与 **`ShuttleIncoming` / `ShuttleLeaving`** skyfaller（`Royalty/Ethereal_Skyfallers.xml`）。
- 客运 **`Ship_PassengerShuttle`** 使用 **`PassengerShuttle`** 世界物体 Def 与对应入港/离港 ThingDef。
- 到达侧常见 **`TransportersArrivalAction_TransportShip`** 等，通过 **`CompShuttle.Props.shipDef`** 与 **`TransportShipDef`** 还原舰船逻辑。

### 5.7 与 DMSNF 火箭的关系

DMSNF 运载火箭仅使用 **`CompLaunchable_TransportPod` + CompTransporter`**，**无 `CompShuttle`**，**不**进入 **`TransportShip`** / **`ShipJob_FlyAway`** 管线；世界飞行仍与运输舱一致（第 12 节）。

---

## 6. 世界地图阶段：`TravellingTransporters`

`worldObjectDef` 默认为 **`TravellingTransporters`**（`WorldObjectDef` 的 label 为 transport pods）。该类：

- 持有多个 **`ActiveTransporterInfo`**（与编组 `groupID` 对应）
- 按 **`traveledPct`** 在起点与终点球面位置之间插值绘制
- 到达后根据 **`TransportersArrivalAction`** 执行：降落、加入商队、攻击据点、送礼等（具体类在 `RimWorld.Planet` 命名空间下，如 `TransportersArrivalAction_FormCaravan`、`TransportersArrivalAction_VisitSettlement` 等）

玩家殖民者是否在舱内会影响到达提示（例如无殖民者时内容丢失类消息），逻辑与 **`PodsHaveAnyFreeColonist`** 等属性相关。

---

## 7. 落地与地图再现

飞行结束由 **`FlyShipLeaving` / 到达逻辑** 与 **`TransportersArrivalAction`** 配合：通常会在目标地图生成 **`ActiveDropPod`**（或自定义的 **`ActiveTransporter`**）并卸载内容，或转入商队、触发战斗等。自定义运输舱若改用 **`activeTransporterDef`**，需保证该 **`ThingDef`** 与 skyfaller、到达行为兼容。

---

## 8. 编组规则（`CompTransporter`）

- 相邻、同类型的多个运输舱/发射单位可共享 **`groupID`**，**一齐装载、一齐发射**。
- 原版穿梭机在 **`CompProperties_Transporter`** 中常设 **`max1PerGroup`**，且代码上 **`DropPodUtility.IsShuttle`** 要求编组 **恰好一枚** `CompTransporter`，与多舱编组运输舱区分。
- **`Command_LoadToTransporter`** 等对 **`CompLaunchable_TransportPod`** 会解析 **`FuelingPortSource?.parent`**，保证装载指令与发射台关系一致。
- **`Building_PodLauncher`** 使用 **`ThingDefOf.TransportPod`** 提供“在燃料口自动放置蓝图”等便捷操作。

---

## 9. 模组扩展建议

| 目标 | 建议 |
|------|------|
| 改运力 | 在 **`CompProperties_Transporter`** 设 **`massCapacity`** |
| 改射程/油耗 | 在 **`CompProperties_Launchable`**（或 `CompProperties_Launchable_TransportPod`）调整 **`fuelPerTile`、`minFuelCost、fixedLaunchDistanceMax`** |
| 不依赖发射台燃料 | `CompProperties_Launchable_TransportPod` 设 **`requiresFuelingPort>false`**，并自行评估是否需在建筑上加 **`CompRefuelable`** 或完全依赖 `fixedLaunchDistanceMax` 等 |
| 自定义外观/落地表现 | 自定义 **`skyfallerLeaving`**、可选 **`activeTransporterDef`**，并测试 **`TransportersArrivalAction`** 与多层地图 |
| 自定义到达逻辑 | 新增 **`TransportersArrivalAction` 子类** 并在世界目标选择流程中挂接（与 `CompLaunchable.ChoseWorldTarget` / `GetOptionsForTile` 生态一致） |
| 自定义穿梭机 | 通常需 **`CompShuttle` + `CompTransporter`**；若要走 **玩家选世界格** 发射，加 **`CompProperties_Launchable`**（及本体 **`CompRefuelable`** 或与任务一致的燃料逻辑），并配置 **`TransportShipDef`**（入港/离港 skyfaller、**`worldObject`**）；若仅任务/许可接送，可像帝国 **`Shuttle`** 一样不设 **`CompLaunchable`**，离图用 **`ShipJob_FlyAway`**（第 5 节） |

---

## 10. 关键符号速查

- **Def**：`TransportPod`、`PodLauncher`、`DropPodLeaving`、`ActiveDropPod`、`TravellingTransporters`（`WorldObjectDef`）；穿梭机另含 **`Shuttle`**、`TravelingShuttle`、`Ship_Shuttle`（`TransportShipDef`）、Odyssey **`PassengerShuttle`** / **`Ship_PassengerShuttle`** 等
- **C#**：`CompTransporter`、`CompLaunchable`、`CompLaunchable_TransportPod`、`CompProperties_Launchable`、`CompShuttle`、`CompProperties_Shuttle`、`TransportShip`、`TransportShipMaker`、`ShipJob_FlyAway`、`Building_PodLauncher`、`TravellingTransporters`、`FlyShipLeaving`、`ActiveTransporter`、`DropPodUtility.AsShuttle`
- **DMSNF 发射特效（见 §12.9）**：`Building_DMSNFLaunchpadS`、`INotifyLaunchableLaunch`、`MapComponent_DMSNFLaunchBlastFX`、`CompRocketExhaustTrail`

---

## 11. 参考来源

- 游戏内 XML：`Core`（及需多层/轨道时 `Odyssey`）中 `TransportPod`、`PodLauncher`、`DropPodLeaving` 与相关 `ThingDef` / `WorldObjectDef`
- 程序集逻辑：`RimWorld` / `Verse` 中上述类型；若本地挂载官方 C# 源码，可直接对照：
  - `Source/RimWorld/CompLaunchable.cs`（`TryLaunch`、`FlyShipLeaving` 生成与字段写入）
  - `Source/RimWorld/FlyShipLeaving.cs`（离图后 `TravellingTransporters` 交接）
  - `Source/RimWorld/Skyfaller.cs`（`DrawPos`、`Tick`、`reversed` 与 `LeaveMapAfterTicks`）
  - `Source/RimWorld/SkyfallerDrawPosUtility.cs`（`DrawPos_Decelerate` 等位移公式）
  - `Source/Verse/SkyfallerProperties.cs`（`skyfaller` 区块各字段默认值）
  - `Source/RimWorld/CompShuttle.cs`、`Source/RimWorld/TransportShip.cs`、`Source/RimWorld/ShipJob_FlyAway.cs`、`Source/RimWorld/TransportShipMaker.cs`、`Source/RimWorld/DropPodUtility.cs`（`AsShuttle` / `IsShuttle`）
  - `Defs/Core/ThingDefs_Buildings/Buildings_Exotic.xml`（`Shuttle`）、`Defs/Royalty/ShipObjectDefs/TransportShipDefs.xml`（`Ship_Shuttle`）、`Defs/Odyssey/ThingDefs_Buildings/Buildings_Misc.xml`（`PassengerShuttle` 与 `CompProperties_Launchable` 示例）

*文档由 DMSNF 模组维护，便于与自定义运载火箭等 Def 对齐行为。*

---

## 12. DMSNF 火箭发射：在 Transport Pod 管线之上

DMSNF 的运载火箭**不实现独立的世界飞行逻辑**，而是在 **第 1～4、6～7 节** 的原版 **`CompTransporter` + `CompProperties_Launchable_TransportPod`** 链路上运行（**不涉及第 5 节穿梭机 / 运输船分支**）：装载、编组、选目标、`TryLaunch`、世界航行、落地等与 **`TransportPod`** 相同。模组差异集中在：

1. **自定义发射台建筑**（`DMSNF_LaunchpadS` / `DMSNF_LaunchpadL`）替代或并行于 **`PodLauncher`**；
2. **Harmony 补丁**把「燃料口格」从原版的前方偏移改为**发射台占地中心**，使大型占地发射台与 `FuelingPortUtility` 兼容；
3. **`PlaceWorker_NeedsFuelingPort` 补丁**约束火箭/助推器只能放在 DMSNF 发射台**中心**，并区分小型/大型台与重型火箭；禁止把 DMSNF 火箭放在**原版**运输舱发射器上；
4. **可回收第一级**（`*_Returned` 建筑）通过 **`JobDriver_RebuildRocket`** 在发射台中心消耗材料后**替换**为完整火箭 Thing。

相关 Def 主要在 **`1.6/Defs/Things_buildings/Building_SpaceLaunchTechnology/`**（`DMSNF_LauncherPad.xml`、`DMSNF_Rockets.xml`、`DMSNF_RocketReturned.xml`）、**`1.6/Defs/ThingDefs_Misc/Ethereal/DMSNF_RocketSkyfallers.xml`**（离港/入轨 skyfaller、贴图与离港尾迹 Comp）；C# 在 **`Source/DMSNF/SpaceLaunch/LaunchPad/`**（发射台与 Harmony）及 **`Source/DMSNF/SpaceLaunch/`**（离港 **`ThingComp`** 尾迹）。

---

### 12.1 发射台 Def（`DMSNF_LauncherPad.xml`）

| defName | 说明 |
|---------|------|
| **`DMSNF_LaunchpadS`** | 小型发射台，`building.hasFuelingPort` + `CompProperties_Refuelable`（化合燃料，容量 1000）；**`thingClass`** 为 **`Building_DMSNFLaunchpadS`**（实现 **`INotifyLaunchableLaunch`**，用于发射瞬间台心径向特效，见 **12.9 节**） |
| **`DMSNF_LaunchpadL`** | 大型发射台，同上，容量 3000；**`thingClass`** 为 **`Building_DMSNFLaunchpadL`**（同样实现 **`INotifyLaunchableLaunch`**，大型台台心点火 + 两侧导流槽柱状烟特效，见 **12.9 节**） |

二者均带 **`PlaceWorker_FuelingPort`**、**`PlaceWorker_NotUnderRoof`**。燃料仍通过 **`CompRefuelable`** 供给 **`CompLaunchable_TransportPod.Refuelable`**（见第 3.1 节）。

---

### 12.2 运载火箭 Def（`DMSNF_Rockets.xml` 等）

火箭 Thing 与原版运输舱同级配置，典型结构：

- **`CompProperties_Transporter`**（可选 **`massCapacity`** 等）；
- **`CompProperties_Launchable_TransportPod`** + **`skyfallerLeaving`**（指向各型 **`DMSNF_FlyShipLeaving_*`**，见 **12.8 节**）；并建议设置 **`activeTransporterDef`** 与建筑上的 **`dropPodActive`** / **`dropPodFaller`** 一致，与 `DropPodUtility.MakeDropPodAt` 落地逻辑对齐；
- 建筑 **`ThingDef`** 上：**`dropPodFaller`**（入轨 skyfaller，**`DMSNF_DropPodIncoming_*`**）、**`dropPodActive`**（落地后未开舱的 **`DMSNF_ActivePod_*`**）；
- **`PlaceWorker_NeedsFuelingPort`**、**`PlaceWorker_NotUnderRoof`**；
- **`ITab_ContentsTransporter`**。

**代码里识别的「DMSNF 火箭」**（`CenteredFuelingPortUtil.IsDMSNFRocket`）：`defName` 以 **`DMSNF_Building_CV`** 开头，或 **`DMSNF_TestRocket`**。  
**重型火箭**（禁止在 **`DMSNF_LaunchpadS`** 上使用）：**`DMSNF_Building_CV12R`**、**`DMSNF_Building_CV8R`**、**`DMSNF_Building_CV10R`**（与 `CenteredFuelingPortUtil.IsHeavyRocket` 保持一致）。

**扩展方法 `ThingDef.IsRocket()`**（`ThingDefExtensions.cs`）：若存在 **`CompProperties_Launchable_TransportPod`** 且 **`requiresFuelingPort == true`**，则视为火箭；若 `requiresFuelingPort` 为 false（远古/机械舱等），则不算火箭，避免误判。无该 comp 时仍 fallback 到上述 `defName` 规则。

---

### 12.3 居中燃料口：`FuelingPortUtility` 补丁

文件：**`Patches/FuelingPortUtilityPatches.cs`**；Harmony 由 **`DMSNF.AutoMiner`** 对程序集 **`PatchAll`** 时一并注册（**勿**再对同一程序集重复 `PatchAll`，见 `HarmonyPatches_Retrofit` 注释）。

| 目标 | 行为 |
|------|------|
| **`GetFuelingPortCell(Building)`** | 若建筑为 DMSNF 发射台，**直接返回 `podLauncher.Position`**（Prefix 跳过原版偏移） |
| **`GetFuelingPortCell(IntVec3, Rot4)`** | Postfix：若该格上的建筑是 DMSNF 发射台，把结果**改为中心格**（避免 `Find.CurrentMap == null` 时用 Postfix） |
| **`FuelingPortGiverAtFuelingPortCell`** | Postfix：原版未找到 giver 时，若该格建筑是 DMSNF 发射台，则**把该建筑当作燃料口提供者**；若 **`map == null`** 则直接返回，避免在极端调用路径下 **NRE** |

效果：火箭占 **`PlaceWorker_NeedsFuelingPort`** 所校验的「燃料口格」时，与 **`CompLaunchable_TransportPod`** 查找的 **`FuelingPortSource`** 一致，均为**发射台本体所在格**，而不是原版单格发射器前方的附属格。

---

### 12.4 放置规则：`PlaceWorker_NeedsFuelingPort` 与幽灵绘制

文件：**`Patches/PlaceWorker_NeedsFuelingPortPatches.cs`**。

逻辑概要：

1. **燃料口提供者是原版发射器**（`hasFuelingPort` 且非 DMSNF 台）：**禁止**放置 `IsDMSNFRocket` 与 **`IsRocketReturnedFirstStage`**（返回舱）；原版 **`TransportPod`** 仍走原版判定。  
2. **燃料口提供者是 DMSNF 发射台**：  
   - **返回舱**（`DMSNF_Building_CV3R_Returned` / `CV8R_Returned` / `CV12R_Returned`）：**中心必须与发射台 `Position` 一致**；**`CanRebuildOnPad`**——大型台支持全部；小型台**仅 CV-3 返回舱**；中心格不能已有其他火箭/返回舱。  
   - **DMSNF 火箭**：同样**必须压在台心**；**`CanLaunchFromPad`**——小型台不允许重型火箭；占用检测同上。  
   - 其他（如原版运输舱）**return true**，交给原版逻辑。

**`DrawGhost`**：对 `ThingDef.IsRocket()` 或返回舱，在鼠标下若为 DMSNF 发射台，用绿/红片在中心提示可否放置（Prefix 拦截原版绘制）。

**`PlaceWorker_FuelingPortPatches`**：DMSNF 发射台蓝图时，燃料口幽灵画在**中心**（使用反射取原版 `PlaceWorker_FuelingPort` 材质或纯色兜底）。

**`PlaceWorker_NotUnderRoof_DrawGhost_Patch`**：对**仅带 `PlaceWorker_NotUnderRoof`** 的返回舱，在 `PlaceWorker.DrawGhost` Postfix 里补一层中心点提示（与上协同）。

---

### 12.5 助推器返回舱与重建流程

**Def**：`DMSNF_RocketReturned.xml` 中三个 **`*_Returned`**，无 `CompTransporter` / Launchable，可 **`MinifiedThing`** 搬运；放置仍受上节与 **`PlaceWorker_NotUnderRoof`** 约束。

**配方数据**：**`RocketRebuildCost.GetCost(returnedDefName)`** 返回钨钢/钢铁/玻璃钢/塑钢纤维/零部件等数量及 **`TargetRocketDefName`**（`CV3R_Returned` → `DMSNF_Building_CV3R` 等，与 `defName` 去 `_Returned` 一致）。

**玩家指令**：**`RocketReturnedRebuildPatch`** 对 **`Building.GetGizmos`** Postfix，为返回舱增加 **「重建火箭」**；有效性依赖 **`FuelingPortUtility.FuelingPortGiverAtFuelingPortCell`** + 是否在 **DMSNF 台心** + **`CanRebuildOnPad`** + 中心无其他火箭/返回舱（与放置规则对齐）。点击后派发 **`JobDef`**：**`DMSNF_RebuildRocket`**（`JobDriver_RebuildRocket`），目标 A=返回舱、B=发射台。

**自动工作**：**`WorkGiver_RebuildRocket`**（`WorkType`：**Construction**）在条件满足时为殖民者生成同一 Job。

**`JobDriver_RebuildRocket`** 流程简述：

1. 按 **`RocketRebuildCost`** 逐项 **`HaulResourceToils`**：找图内最近资源 → 预留 → 搬运到返回舱格 → **从手中扣栈消耗**（非放入建筑存储）；  
2. 到达返回舱后，**建造类 Toil**（约 3000 基础工作量 × 建造速度），涨 **Construction** 技能；  
3. **`CompleteRebuild`**：**销毁返回舱**，在同一格 **`ThingMaker.MakeThing` + `GenPlace.TryPlaceThing`** 生成 **`TargetRocketDefName`** 对应火箭。

---

### 12.6 源码与 Def 索引

| 路径 | 职责 |
|------|------|
| `SpaceLaunch/LaunchPad/CenteredFuelingPortUtil.cs` | 发射台/火箭/返回舱/重型判定与 **`CanLaunchFromPad` / `CanRebuildOnPad`** |
| `SpaceLaunch/LaunchPad/ThingDefExtensions.cs` | **`ThingDef.IsRocket()`** |
| `SpaceLaunch/LaunchPad/RocketRebuildCost.cs` | 重建材料表 |
| `SpaceLaunch/LaunchPad/JobDriver_RebuildRocket.cs` | 重建 Job 流程 |
| `SpaceLaunch/LaunchPad/WorkGiver_RebuildRocket.cs` | 殖民者自动重建 |
| `SpaceLaunch/LaunchPad/Patches/*.cs` | 上文各 Harmony 补丁（由 **`AutoFacilities/HarmonyPatches/AutoMiner.cs`** 统一 `PatchAll` 注册；含 **`MapInject_LaunchBlastFXPatch`**：`Map.FinalizeInit` 注入地图组件） |
| `SpaceLaunch/LaunchPad/Building_DMSNFLaunchpadS.cs` | 小型台 **`INotifyLaunchableLaunch`**；**勿在回调中读 `launchable.Refuelable`**（见 §4） |
| `SpaceLaunch/LaunchPad/MapComponent_DMSNFLaunchBlastFX.cs` | 发射台径向波次调度（仅在有待处理波时于 **`MapComponentTick`** 推进） |
| `SpaceLaunch/LaunchPad/LaunchPadRadialBlastSpawner.cs` | 台心爆发（闪、热光、火、尘）；小型台 **两层全向地面烟**；大型台 **台心烟 + 两侧导流槽柱状烟**（`FleckDefOf.Smoke` 等） |
| `SpaceLaunch/CompProperties_RocketExhaustTrail.cs`、`CompRocketExhaustTrail.cs` | 离港 Skyfaller 尾部间歇烟雾 **`ThingComp`** |
| `1.6/Defs/JobDefs/DMSNF_Jobs.xml` | **`DMSNF_RebuildRocket`** → **`JobDriver_RebuildRocket`** |
| `1.6/Defs/WorkGiverDefs/DMSNF_WorkGivers.xml` | **`DMSNF_RebuildRocket`** WorkGiver |
| `1.6/Defs/ThingDefs_Misc/Ethereal/DMSNF_RocketSkyfallers.xml` | **`DMSNF_RocketLeavingBase`** / **`DMSNF_FlyShipLeaving_*`**、**`DMSNF_RocketIncomingBase`** / **`DMSNF_DropPodIncoming_*`**、**`DMSNF_ActivePod_*`** |

---

### 12.7 扩展模组时的注意点

- 新增 **DMSNF 风格火箭**：除 XML 外，若希望被 **「禁止上原版发射器」「台心放置」** 等规则识别，需把 **`defName`** 纳入 **`CenteredFuelingPortUtil.IsDMSNFRocket`**（或改为配置化 / 统一 `modExtension` 标记，当前为硬编码）。  
- 新增 **重型** 或 **返回舱**：同步扩展 **`IsHeavyRocket`**、**`IsRocketReturnedFirstStage`**、**`RocketRebuildCost.GetCost`** 与 **`CanRebuildOnPad`**。  
- **轨道层 / 自定义到达**：仍受 **`CompLaunchable`** 与 **`TransportersArrivalAction`** 原版行为约束；若需与 Odyssey 等机制深度集成，需在目标选择与到达类上另行扩展（本目录当前未改世界到达逻辑）。

---

### 12.8 离港/入轨 Skyfaller 与轨迹（`DMSNF_RocketSkyfallers.xml`）

模组为每型运载火箭配置了 **离港**（`FlyShipLeaving`）、**入轨**（`DropPodIncoming`）与 **地面未开舱**（`ActiveTransporter`）的独立 `ThingDef`，贴图与各火箭建筑一致（如 CV-1 使用 **`R7_Rocket`**，其余多用 **`Rocket`**）。

#### 共用抽象父类

| 抽象 `ThingDef` | 继承 | 作用 |
|-----------------|------|------|
| **`DMSNF_RocketLeavingBase`** | `DropPodLeaving` | 所有 **`DMSNF_FlyShipLeaving_CV12R` / `CV8R` / `CV10R` / `CV3R` / `CV1R`** 的父类，内含统一 **`skyfaller`**（轨迹、时长、匀加速等） |
| **`DMSNF_RocketIncomingBase`** | `DropPodIncoming` | 所有 **`DMSNF_DropPodIncoming_*`** 的父类，内含与离港 **时间镜像** 的入轨曲线 |

各具体 Def 仅覆盖 **`graphicData`**（`texPath`、`drawSize`、`drawOffset` 等），并在离港子类上设 **`drawRotated>false`**，避免与 skyfaller 的 **`angle`** 叠 **`Rot4`** 旋转。

#### 离港（发射）轨迹要点

- **`movementType`**：`Decelerate`；**`reversed`**：`true`（与原版离港一致，见 §4.1）。
- **`ticksToImpactRange`**：`0~0`，使 **`TimeInAnimation`** 从 0 单调到 1，便于用曲线精确控制全程。
- **`ticksToDiscardInReverse`**：`320~320`，与 **`LeaveMapAfterTicks`** 对齐，总时长约 320 tick。
- **角度 `angleCurve`（与位移共用同一 `angle` 字段）**  
  - 位移方向为 **`FromAngleFlat(angle - 90°)`**（`SkyfallerDrawPosUtility.PosAtDist`）。**不可**误用 **`FlyerLeaving` 式的约 90°**：`angle = 90` 时 **`FromAngleFlat(0)`** 指向地图 **+X**，会出现「横倒、向右飞」的错觉。  
  - 前段 **`angle = 0`**：位移沿 **`FromAngleFlat(-90°)`**（地图 **+Z**），**`rotateGraphicTowardsDirection`** 下偏航为 0，贴图保持 **竖直**、慢起。  
  - 后段再过渡到约 **`-33.7°`**（与 **`Skyfaller.DefaultAngle` / 原版运输舱离港主航向** 同量级），形成斜向加速离图。
- **朝向**：**`rotateGraphicTowardsDirection>true`**，且子 Def **`graphicData.drawRotated>false`**，使尖头与水平面内飞行方向一致。
- **匀加速（沿当前航向的标量感）**：**`speedCurve`** 取常数 **1**（仅 `(0,1)~(1,1)`），**`speed`** 当前为 **1.10**。此时 **`CurrentSpeed`** 不随 **`TimeInAnimation`** 变化；**`DrawPos_Decelerate`** 下 **`dist ∝ ticksToImpact²`**，在航向固定的小段内等价于匀加速。航向仍随 **`angleCurve`** 变化，属设计上的折中。
- **阴影**：矩形 **`SkyfallerShadowRectangle`**，与长箭体更匹配。

#### 入轨（返回）轨迹要点

- **`DropPodIncoming`**、**`Decelerate`**、**非 reversed**；**`ticksToImpactRange`**：`320~320`，与离港总时长一致。
- 入港 **`TimeInAnimation`** 亦为 **0→1**（**`1 - ticksToImpact / ticksToImpactMax`**），故对离港曲线做 **时间镜像**：在 **`t_leave`** 与 **`t_inc = 1 - t_leave`** 上取 **相同角度与 speed 系数**，得到 **「先沿约 -33.7° 快速接近 → 末段收至 0° 竖直并减速」**，与发射 **「先竖直慢起 → 再斜向加速」** 相反。
- 同样使用 **`rotateGraphicTowardsDirection`** 与各子 Def 的 **`drawRotated>false`**。

#### 与建筑的衔接（`DMSNF_Rockets.xml`）

每型火箭的 **`CompProperties_Launchable_TransportPod`** 填写 **`skyfallerLeaving`**、**`activeTransporterDef`**；同一 `ThingDef` 上填写 **`dropPodFaller`**、**`dropPodActive`**，与 **`DropPodUtility`** / **`CompLaunchable.TryLaunch`** 行为一致（参见 §4、`DropPodUtility.MakeDropPodAt`）。

#### 调参提示

- 改 **总时长**：离港调 **`ticksToDiscardInReverse`**；入轨调 **`ticksToImpactRange`**，并 **成对** 重算镜像曲线关键点。  
- 改 **快慢**：在 **`speedCurve`** 已为常数 1 的前提下，主要调 **`speed`**。  
- 改 **竖直段占比**：调 **`angleCurve`** 中 **`angle = 0`** 的平台区间。  
- 新火箭型号：新增 **`DMSNF_FlyShipLeaving_*` / `DMSNF_DropPodIncoming_*` / `DMSNF_ActivePod_*`** 三联，**`ParentName`** 指向上述抽象父类，并在建筑 Def 上挂接四个字段。
- **离港尾迹**：抽象父类 **`DMSNF_RocketLeavingBase`** 已挂 **`CompProperties_RocketExhaustTrail`**（`intervalTicks`、`tailOffset`、`smokeScale`、`jitter`）；子型号若箭体比例差异大，可在子 Def 中覆盖 **`comps`** 或调整 **`tailOffset`**。

---

### 12.9 发射与离港视觉特效（小型台 + 离港 Skyfaller）

本节对应原版 **`FleckMaker`** / **`EffecterDef`** 思路：爆炸感多用 **`ThrowExplosionInterior`（`ExplosionFlash`）**、**`ThrowHeatGlow`**、**`ThrowSmoke`**、**`ThrowDustPuffThick`** 等；**不**依赖每 tick 大量粒子，径向波按 **环间隔 tick** 与 **每环抽样格数** 封顶。

#### 12.9.1 发射台：台心向外半径 3 格（Chebyshev 环）

> **与当前源码一致的行为摘要**：小型台为 **`MapComponent_DMSNFLaunchBlastFX`** 调度的 **台心爆发** + **约 90 tick** 内 **`SpawnLaunchpadSmallGroundSmokeTick`** 两层全向地面烟（**无**尾向扇形烟层）；大型台为台心爆发 + **约 180 tick** 内 **`SpawnLaunchpadLDiversionColumnSmokeTick`** 两侧导流槽柱状烟。下文 Chebyshev 环为历史设计记录，**当前 `LaunchPadRadialBlastSpawner` 中已无该实现**。

- **触发**：**`DMSNF_LaunchpadS`** 使用 **`Building_DMSNFLaunchpadS`**，实现 **`INotifyLaunchableLaunch`**。原版 **`TryLaunch`** 在扣油、生成 **`FlyShipLeaving`**、**`Destroy`** 运输舱/火箭并 **`Spawn`** skyfaller 之后，若 **`refuelable.parent`** 为该建筑，则调用 **`Notify_LaunchableLaunched`**。
- **调度**：**`MapComponent_DMSNFLaunchBlastFX`**（经 **`MapInject_LaunchBlastFXPatch`** 在 **`Map.FinalizeInit`** 注入每张地图）。**`ScheduleBlast`** 以 **`FuelingPortUtility.GetFuelingPortCell(launchpad)`** 为台心（与居中燃料口一致）。
- **时间轴**：**t0** 台心爆发（闪光 + 热光 + 少量烟/厚尘）→ 每隔 **`LaunchPadRadialBlastSpawner.TicksBetweenRings`（8）** 播放 **Chebyshev 距离 1、2、3** 的正方形环；每环在环上格点中 **Shuffle 后最多 6 次** 主烟 + 概率薄尘，避免整环刷满。
- **常量**：**`LaunchPadRadialBlastSpawner`** 内可调 **`MaxRingRadius`、`TicksBetweenRings`、`MaxFlecksPerRing`、`CenterSmokePuffs`** 等。

**大型台 `DMSNF_LaunchpadL`** 使用 **`Building_DMSNFLaunchpadL`**，与小型台同样实现 **`INotifyLaunchableLaunch`**，经同一 **`MapComponent_DMSNFLaunchBlastFX`** 调度；持续烟为导流槽柱状烟而非小型台的全向地面烟分层。

#### 12.9.2 离港箭体：尾部间歇烟雾轨迹

- **挂载**：**`DMSNF_RocketLeavingBase`** 的 **`comps`** 含 **`CompProperties_RocketExhaustTrail`** → **`CompRocketExhaustTrail`**（**`Source/DMSNF/SpaceLaunch/`**）。所有 **`DMSNF_FlyShipLeaving_*`** 继承该抽象 Def 即自动带尾迹。
- **逻辑**：在 **`CompTick`** 中用 **`IsHashIntervalTick(intervalTicks)`**（默认 **5**）调用 **`FleckMaker.ThrowSmoke`**；落点在 **`DrawPos` 沿航向反方向、距离约 **`tailOffset`**（世界单位，约米）处，并带 **`jitter`**。航向角按与 **`Skyfaller`** 一致的 **`TimeInAnimation`（reversed）** 对 **`angleCurve`** 求值；因在 Tick 中 **`angle` 字段可能尚未经绘制路径刷新，会在采样前写回 **`skyfaller.angle`** 再读 **`DrawPos`**，与 **`DrawPos_Decelerate`** 一致。
- **性能**：非每 tick 喷 fleck；可选低概率附加 **`ThrowDustPuff`** 增体积感。

#### 12.9.3 `Notify_LaunchableLaunched` 实现注意（与 §4 一致）

- **不要**在回调里访问 **`launchable.Refuelable`** 或依赖运输舱 **`parent.Map`**。  
- 若需区分「是否本台供油」，应依赖原版已保证的 **`refuelable.parent`** 引用关系，或仅在回调中使用 **`this`（发射台）** 与 **`Spawned`** 等安全状态。
 
---

## 13. DMSNF 火箭离港尾焰调优记录与当前问题

> 本节完整合并自 `DMSNF_RocketLaunch_Exhaust_Tuning_Status.md`，作为离港尾焰的详细技术说明。

### 13.1 背景目标

1. 起飞流程分阶段（前段无火焰，后段再点火）。  
2. 火焰起始位置可控（贴近喷口）。  
3. 减轻中后段高速飞离时，离散火焰 Fleck 与箭体“掉队分裂”的观感。  
4. 在可见性与性能之间保持平衡。

### 13.2 涉及文件

- `1.6/Defs/ThingDefs_Misc/Ethereal/DMSNF_RocketSkyfallers.xml`  
- `Source/DMSNF/SpaceLaunch/CompProperties_RocketExhaustTrail.cs`  
- `Source/DMSNF/SpaceLaunch/CompRocketExhaustTrail.cs`  
- 归档参考：`DMSNF_Rocket_Archived_Designs.md`（A 章：左右喷烟历史方案）

### 13.3 当前机制（已实现）

#### 13.3.1 离港曲线与阶段化（XML）

- `ticksToDiscardInReverse = 640` 作为离港总时长框架。  
- `speedCurve`：慢起步后逐步加速。  
- `initialLateralPhasePct`：第一阶段内火箭本体不喷火、不喷烟；初段地面观感由发射台径向特效负责（见 12.9.1 节）。

#### 13.3.2 尾焰组件参数（`CompProperties_RocketExhaustTrail`）

在原有阶段与高速收敛项之外，增加了**连续主焰相关**字段（在 XML 中可配）：

- `enableContinuousFlame`：第二阶段是否启用“连续主焰”增强路径（强制单束 + 主束 scale 下限，不再生成静态 Fleck 链）。  
- `continuousFlameStartComp01`：`PostDraw` 锥形与 `lastComp01` 混合的起算阈值。  
- `continuousFlameLength / continuousFlameWidth`：`PostDraw` 锥形尺度参考。  
- `continuousFlameMinAlpha / continuousFlameMaxAlpha`：仅作用于 `PostDraw` 纯色锥形叠层。

#### 13.3.3 运行时逻辑（`CompRocketExhaustTrail`）

- `comp01`：`max(高速段 evaluate 插值, 速度插值)`，与 `ResolveComp01` 一致，用于寿命、分段、尺寸与概率收敛。  
- 第二阶段 + `enableContinuousFlame` 时（`continuousFlameActive`）：  
  1. 原主焰分支强制可见且单束化：  
     - `forcedFlameSpawnChance = 1`，避免高速概率压缩导致“看不见主焰”；  
     - `singleBeamMode`：每 tick 只保留一批主焰；`velocityAngle = rotation + 180`（尾向），`velocitySpeed = 0`；  
     - 连续模式下对主束 `flameScale` 设下限，叠火分段数至少为 3。  
  2. 已移除：沿 `-forward` 的静态多段 Fleck 链（链尾段曾易被误认为“一束极小火焰”）。
- `PostDraw` 纯色双段锥形沿 `-forward` 绘制，作为可选视觉叠层。  
  - 注意：离港 Skyfaller 上 `ThingComp.PostDraw` 的调用时机与普通地面建筑不同，历史上出现过“仅依赖 PostDraw 时主焰不可见”的情况，因此**主可见性以 `ThrowExhaust` Fleck 路径为准**，`PostDraw` 只作补充。

#### 13.3.4 离散 Fleck 分裂的根因

- 赋予 Fleck 非零 `velocitySpeed` 或较长 `solidTimeOverride` 时，箭体高速位移会导致旧粒子相对滞后，形成“分裂”感。  
- 当前策略通过**零抛射速度 + 缩短寿命 + 单束**缓解，而非完全换用独立渲染管线。

### 13.4 参数调参提示（XML）

- 整体更长/更粗：提高 `plumeExtraSegments` / `extendedPlumeExtraSegments`（连续模式下单束仍至少 3 段）；  
  `continuousFlameLength` / `continuousFlameWidth` 主要影响 `PostDraw` 锥形。  
- 高速更“干净”：  
  - 非连续模式：可通过 `highSpeedFlameSpawnChance` 或各类 `highSpeed*` 倍率调整；  
  - 连续模式：主焰生成已被强制为每 tick 一束，主要通过尺寸与寿命相关字段控制观感。  
- 关闭连续增强路径：将 `enableContinuousFlame` 设为 `false`，行为回退为仅原有多批/单束 Fleck 逻辑（仍受 `comp01` 与曲线影响）。

### 13.5 已知踩坑记录（调试备忘）

1. **尾焰方向**：喷口在箭体后方时，视觉上的尾焰喷射方向应为飞行前向的反方向；单束模式使用 `rotation + 180`；`PostDraw` 锥形使用 `-forward` 位移，避免画到箭体前方被遮挡或不可见。  
2. **勿单独依赖 `PostDraw` 做主焰**：在离港实体上可能与预期不一致；主通道必须在 `CompTick` → `ThrowExhaust` 中保证可见。  
3. **`exhaustCurve` 在 evaluate 早期为 0**：若主焰 scale 完全绑定 `exhaustBase`，可能出现极弱或不可见；连续模式下对主束 scale 有下限；`PostDraw` 尺度仍读 `continuousFlameLength / continuousFlameWidth`。

### 13.6 后续可选方向

- 若仍不满意 Fleck 上限，可考虑：自定义 `Graphic` / `Fleck` 子类、或在引擎确认的可靠 `Draw` 注入点中绘制与喷口绑定的条带；  
  这类改动面会明显大于当前「XML + Comp」方案，需要综合评估。

---

## 14. DMSNF 火箭贴图逻辑名与占位资源映射

> 用于记录各型号火箭在「整体 / 返回舱 / 第一级推进器」三类部件上的逻辑命名与当前占位 `texPath`，便于与 XML / 美术资源对齐。

### 14.1 型号前缀与三类逻辑名

- CV-3：`ZQ`  
- CV-8：`NG`  
- CV-10：`CZ`  
- CV-12：`SS`  
- CV-1：`R7`

三类逻辑名：

- 整体：`<前缀>_Rocket`  
- 返回舱：`<前缀>_ReturnCarbin`  
- 第一级推进器：`<前缀>_Booster`

### 14.2 当前占位 texPath 概览

#### 14.2.1 整体（建筑 + 离港 Skyfaller）

- `ZQ_Rocket`（CV-3，可回收）  
  - Building：`DMSNF_Building_CV3R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/ZQ_Rocket`  
  - Leaving：`DMSNF_FlyShipLeaving_CV3R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/ZQ_Rocket`
- `NG_Rocket`（CV-8，可回收，占位同通用 `Rocket`）  
  - Building：`DMSNF_Building_CV8R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/Rocket`  
  - Leaving：`DMSNF_FlyShipLeaving_CV8R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/Rocket`
- `CZ_Rocket`（CV-10，不可回收，占位同通用 `Rocket`）  
  - Building：`DMSNF_Building_CV10R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/Rocket`  
  - Leaving：`DMSNF_FlyShipLeaving_CV10R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/Rocket`
- `SS_Rocket`（CV-12，可回收，占位同通用 `Rocket`）  
  - Building：`DMSNF_Building_CV12R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/Rocket`  
  - Leaving：`DMSNF_FlyShipLeaving_CV12R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/Rocket`
- `R7_Rocket`（CV-1，不可回收）  
  - Building：`DMSNF_Building_CV1R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/R7_Rocket`  
  - Leaving：`DMSNF_FlyShipLeaving_CV1R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/R7_Rocket`

#### 14.2.2 返回舱（DropPodIncoming + ActivePod）

按“可回收 = ZQ，占位；不可回收 = R7”映射：

- `ZQ_ReturnCarbin`（CV-3 / CV-8 / CV-12，可回收）  
  - Incoming：`DMSNF_DropPodIncoming_CV3R/8R/12R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/ZQReturnCarbin`  
  - Active：`DMSNF_ActivePod_CV3R/8R/12R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/ZQReturnCarbin`
- `CZ_ReturnCarbin`（CV-10，不可回收，占位同 R7）  
  - Incoming：`DMSNF_DropPodIncoming_CV10R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/R7RetrunCarbin`  
  - Active：`DMSNF_ActivePod_CV10R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/R7RetrunCarbin`
- `R7_ReturnCarbin`（CV-1，不可回收）  
  - Incoming：`DMSNF_DropPodIncoming_CV1R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/R7RetrunCarbin`  
  - Active：`DMSNF_ActivePod_CV1R.graphicData.texPath = Things/Building/SpaceLaunchTechnology/R7RetrunCarbin`

#### 14.2.3 第一级推进器（返场 Booster 链路）

返场链路统一占位到 `ZQ_Booster`，Returned 本体部分型号仍使用通用 `Rocket`：

- Booster Incoming / Active：  
  - `DMSNF_DropPodIncoming_CV3R_Booster/CV8R_Booster/CV12R_Booster.graphicData.texPath = Things/Building/SpaceLaunchTechnology/ZQ_Booster`  
  - `DMSNF_ActivePod_CV3R_Booster/8R_Booster/12R_Booster.graphicData.texPath = Things/Building/SpaceLaunchTechnology/ZQ_Booster`
- Returned 本体（可重建推进器建筑）：  
  - CV-3：`DMSNF_Building_CV3R_Returned.graphicData.texPath = Things/Building/SpaceLaunchTechnology/ZQ_Booster`  
  - CV-8：`DMSNF_Building_CV8R_Returned.graphicData.texPath = Things/Building/SpaceLaunchTechnology/Rocket`（占位，将来可换为 `NG_Booster`）  
  - CV-12：`DMSNF_Building_CV12R_Returned.graphicData.texPath = Things/Building/SpaceLaunchTechnology/Rocket`（占位，将来可换为 `SS_Booster`）

> 若将来为 NG/CZ/SS 提供独立 Booster 贴图，只需在对应 Def 上把 `ZQ_Booster` / `Rocket` 改为 `NG_Booster` / `CZ_Booster` / `SS_Booster`，并在本节同步更新即可。
