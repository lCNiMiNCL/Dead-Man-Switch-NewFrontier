# DMSE 巡航导弹（Missile）机制参考

> **历史归档 / 外部参考**：本文是非当前实现依据的外部模组研究记录。归档日期：2026-12-17。
> 参考源（DMSE 模组）不在本仓库，内容可能随外部版本过期；当前实现 / 主文档见 [`../TransportPod,Shuttle,DMSNF_Rockets机制与实现.md`](../TransportPod,Shuttle,DMSNF_Rockets机制与实现.md)。

本文档整理 **参考模组 DMSE**（历史参考源目录：`参考Source/DMSE`，不在本仓库）中 **Scorer MLS / 巡航导弹** 从地图升空、飞离地图、世界航行到目标地图再入的完整数据流，供 **DMSNF** 在自定义火箭、Skyfaller 子类或世界物体接力逻辑时对照。叙述以 **RimWorld 1.7** 与 DMSE 当时结构为准；原版 `Skyfaller` 行为以 `Source/RimWorld/Skyfaller.cs` 为准。

---

## 1. 目的与符号说明

- **地图阶段**：`ThingDef` `DMSE_SkyFaller_CruiseMissile`，`thingClass` 为 **`DMSE.ScorerProjectile`**（继承 **`Skyfaller`**）。
- **世界阶段**：`WorldObjectDef` `DMSE_WorldObject_CruiseMissile`，`worldObjectClass` 为 **`DMSE.ScorerProjectile_WorldObject`**。
- **再入阶段**：`ThingDef` `DMSE_Incoming_CruiseMissile`（普通下落 Skyfaller，带爆炸参数）。

与运输舱 **`FlyShipLeaving`** 不同：DMSE 在 **`ScorerProjectile.LeaveMap`** 中把 **`worldObject`** 加入世界并 **`CameraJumper`** 到该物体；世界航行逻辑完全在 **`ScorerProjectile_WorldObject`** 内实现，不依赖原版 **`TravellingTransporters`**。

---

## 2. 架构总览

| 阶段 | 类型 | 关键 Def / 类 | 作用 |
|------|------|-----------------|------|
| 发射 | 建筑 + Comp | `DMSE_Building_Scorer`、`CompScorer` | 消耗 `CompRefuelable` 中的 `DMSE_CruiseMissile`，生成升空 Skyfaller 并绑定世界物体 |
| 离图前 | Skyfaller 子类 | `ScorerProjectile` | 沿用原版反向 Skyfaller 计时；覆写 `LeaveMap`、`DrawAt`、曲线与 `trueDrawPos` |
| 离图后 | WorldObject | `ScorerProjectile_WorldObject` | 球面 `Slerp` 从 `initialTile` 飞向 `destinationTile` |
| 落地 | Skyfaller | `DMSE_Incoming_CruiseMissile` | 目标地图选点生成，XML 配置爆炸半径与伤害 |

```
[DMSE_Building_Scorer + CompScorer + CompRefuelable]
        │ Launch(GlobalTargetInfo)
        ▼
[ScorerProjectile @ Map]  ──LeaveMap()──►  Find.WorldObjects.Add(worldObject)
        │                                      │
        │ ticks (reversed)                       ▼
        └──────────────────────────────► [ScorerProjectile_WorldObject]
                                               │ traveledPct → 1
                                               ▼
                                         Targeting + SpawnSkyfaller(incoming)
```

---

## 3. 发射入口（`CompScorer`）

源码：`DMSE/Source/DMSE/CompScorer.cs` 中 **`Launch`**：

1. **`SkyfallerMaker.SpawnSkyfaller(Props.skyfaller, parent.Position + parent.Rotation.AsIntVec3 * 2, map)`** 在发射架朝向前 **两格** 生成 **`DMSE_SkyFaller_CruiseMissile`**。
2. **`scorerProjectile.Rotation`**、**`angle`** 与发射架一致（`Rotation.AsAngle`）。
3. **`WorldObjectMaker.MakeWorldObject(Props.worldObjectDef)`** 得到 **`ScorerProjectile_WorldObject`**，设置 **`Tile`** 为当前地图格、**`destinationTile`** 为世界目标格，**`skyfallerIncoming`** 为 XML 中的来袭 Def（如 `DMSE_Incoming_CruiseMissile`），**`Faction`** 为玩家。
4. **`scorerProjectile.worldObject`** 指向上述世界物体（离图时注册用）。
5. **`Refuelable.ConsumeFuel`** 清空导弹燃料。

Def 关联见 `1.7/Defs/ThingDefs_Buildings/DMSE_Security_Missile.xml`：`CompPropertiesScorer` 的 **`skyfaller`** / **`skyfallerIncoming`** / **`worldObjectDef`**。

---

## 4. 地图阶段：飞离地图的轨迹（原版 + DMSE）

### 4.1 XML 要点（`DMSE_SkyFaller_CruiseMissile`）

- **`skyfaller`**
  - **`movementType`**：`Accelerate`（`DrawPos` 走 **`SkyfallerDrawPosUtility.DrawPos_Accelerate`**）。
  - **`reversed`**：`true` —— 原版每 Tick **`ticksToImpact++`**，达到 **`LeaveMapAfterTicks`** 时调用 **`LeaveMap()`**。
  - **`ticksToDiscardInReverse`**：如 **`300`** —— 生成时写入 **`ticksToDiscard`**，**`LeaveMapAfterTicks`** 取该值（若 `ticksToDiscard > 0`），即 **约 300 tick 后离图**。
  - **`ticksToImpactRange`**：常见为 **`0`**，即初始 **`ticksToImpact == 0`**，**`TimeInAnimation`** 从 0 随 tick 增至 1。
  - **`speedCurve`**、**`rotationCurve`**、**`zPositionCurve`**：与 **`TimeInAnimation`** 联动，控制加速感、额外俯仰、绘制偏移。
- **`anticipationSound`**、**`shadow`** 等：与其它离港 Skyfaller 类似。

### 4.2 原版 `Skyfaller` 中与轨迹相关的量

- **`TimeInAnimation`**（`reversed == true`）：**`ticksToImpact / LeaveMapAfterTicks`**，范围 0→1，供曲线 **`Evaluate`**。
- **`CurrentSpeed`**：若存在 **`speedCurve`**，为 **`speedCurve.Evaluate(TimeInAnimation) * skyfaller.speed`**（未写 `speed` 时用 `SkyfallerProperties` 默认值）。

### 4.3 `ScorerProjectile` 的覆写（`DMSE/Source/DMSE/ScorerProjectile.cs`）

- **`LeaveMap`**：先 **`base.LeaveMap()`**（销毁 Skyfaller），再 **`Find.WorldObjects.Add(worldObject)`**，**`CameraJumper.TryJump(worldObject, Pan)`** —— 玩家视角切到世界地图上的导弹图标。
- **`DrawAt` / `GetDrawPositionAndRotation`**：
  - 当存在 **`zPositionCurve`** 且朝向为 **东/西** 时，将曲线值加到 **`drawLoc.z`**。
  - **`rotationCurve`**：朝向东（`AsInt == 1`）加角，朝向西（`3`）减角；南/北不应用该曲线（与 DMSE 图形朝向约定有关）。
  - 维护 **`trueDrawPos`**、**`trueRotation`**，供尾焰 Comp 与导弹视觉一致。

**结论**：地图上看到的「飞出边界」的轨迹，**主体由原版反向 + Accelerate 的 Skyfaller 绘制与计时决定**；DMSE 通过 **曲线与东西向 z/旋转修正** 以及 **`trueDrawPos`** 对齐特效。

---

## 5. 特效（地图升空段为主）

巡航导弹在**单张地图上的演出**由多层叠加：**Skyfaller 自带的阴影与预期音效**、**`CompEffecterColdLaunch` 的点火 Effecter + 持续 Fleck 尾迹**、以及 **`ScorerProjectile` 维护的 `trueDrawPos/trueRotation`**（保证尾焰与导弹贴图姿态一致）。**世界地图航行**阶段只有 UI 贴图（`WorldObjectDef` 的 `texture` / `expandingIconTexture`），无地图 Fleck。**再入**阶段另有一套 Skyfaller Def，以爆炸与下落朝向为主。

### 5.1 特效分层一览

| 层级 | 配置位置 | 内容 |
|------|----------|------|
| Skyfaller 绘制 | `DMSE_SkyFaller_CruiseMissile` → `skyfaller` | `shadow` / `shadowSize`、**`anticipationSound`**、**`speedCurve`** 等（影响位移与部分时间轴） |
| ThingComp | `CompProperties_EffecterColdLaunch` | **`delayTicks`** 后 **`launchEffectTrigger`**、**`ignitionSound`**、可选 **`effecterDef`**（本导弹 XML 未填）、每 Tick **`ThrowExhaust`** |
| 子类绘制 | `ScorerProjectile.DrawAt` | 二次绘制导弹图、更新 **`trueDrawPos`**、**`trueRotation`**，再画 **`DrawDropSpotShadow`** |
| 世界 | `DMSE_WorldObject_CruiseMissile` | 静态/展开图标，无粒子 |
| 再入 | `DMSE_Incoming_CruiseMissile` | `rotateGraphicTowardsDirection`、更大 `shadowSize`、落地 **`GenExplosion`**（由 Skyfaller **`Impact`** 触发） |

### 5.2 Skyfaller 层：阴影与 `anticipationSound`

`DMSE_Security_Missile.xml` 中升空 Def 指定：

- **`shadow`**：`Things/Skyfaller/SkyfallerShadowDropPod`；**`shadowSize`**：`(2, 2)`。阴影随 Skyfaller 绘制逻辑更新（`ScorerProjectile` 在自定义 `DrawAt` 末尾仍调用 **`DrawDropSpotShadow`**）。
- **`anticipationSound`**：`DropPod_Leaving`（与运输舱离港同类音效）。
- **`anticipationSoundTicks`**：**`-1`**。原版 `Skyfaller.Tick` 在 **`reversed`** 分支里，当 **`ticksToImpact > anticipationSoundTicks`** 时触发一次预期音效；`-1` 表示 **几乎在升空伊始（`ticksToImpact` 从 0 递增）即播放**，与 **`delayTicks`** 后播放的 **`DMSE_Missile_Flight`** 形成**两阶段听感**（环境离港声 → 延迟后的导弹飞行声）。

**`speedCurve` / `rotationCurve` / `zPositionCurve`** 主要改变**屏幕上的轨迹与姿态**；尾焰强度还会通过 Comp 内对 **`speedCurve.Evaluate`** 的引用与「视觉速度」挂钩（见 5.5）。

### 5.3 `CompEffecterColdLaunch`：生命周期与开关条件

源码：`DMSE/Source/DMSE/CompEffecterColdLaunch.cs`，属性类：`CompProperties_EffecterColdLaunch.cs`（含基类里的 **`effecterDef`** 等字段；巡航导弹 XML **未配置 `effecterDef`**，故无持久 **Effecter** 仅依赖 **`launchEffectTrigger`** 一次触发 + Fleck）。

**初始化**

- **`PostSpawnSetup`**：把 **`parent`** 转为 **`ScorerProjectile skyfaller`**。若 ThingClass 被错误替换为非 `ScorerProjectile`，后续逻辑会失效。

**每 Tick（`CompTick`）**

1. **`ticksSinceSpawn++`**。
2. 若 **`ShouldShowEffecter()`** 为假：若存在 **`effecter`** 则 **`Cleanup()`** 并置空，**本 Tick 不抛 Fleck**。
3. 若为真：
   - 当 **`ticksSinceSpawn == delayTicks`**（**仅一帧**）：
     - **`launchEffectTrigger`**：在 **`skyfaller.DrawPos.ToIntVec3()`** 格 **`Spawn`** 后 **`Trigger(skyfaller, skyfaller, -1)`**。DMSE 使用 **`DMS_LaunchDust_Recoilless`**，用于无后坐力炮类同款**发射扬尘/冲击类**演出（具体粒子由 EffecterDef 决定）。
     - **`ignitionSound`**：在 **`trueDrawPos.ToIntVec3()`** 上 **`PlayOneShot`**。与上一行不同：Effecter 用 **`DrawPos`（Skyfaller 逻辑位置格）**，点火声用 **`trueDrawPos`（与导弹贴图对齐后的世界坐标取格）**，二者在曲线修正较大时可能有**一格级**差异。
   - 若配置了 **`effecterDef`**：懒创建 **`effecter`**，每 Tick **`EffectTick(skyfaller, skyfaller)`**。巡航导弹当前 Def **未使用**。
   - **每 Tick 调用** **`ThrowExhaust(trueDrawPos, trueRotation, num, speed)`**，其中：  
     **`num = ticksSinceSpawn / (ticksToDiscard + delayTicks)`**（浮点除法），**`speed = speedCurve.Evaluate(num)`**（再乘以 XML 中未写时 Skyfaller 默认 **`speed`** 因子的问题：此处代码只传入 **`Evaluate(num)`**，与原版 **`CurrentSpeed`** 完整公式相比**少了显式 `× skyfaller.speed`**，若日后在 Def 里把 `speed` 改成非 1，尾焰速度与机体位移可能略不一致）。

**`ShouldShowEffecter` 为真的全部条件**

- **`parent.Spawned`**
- **`skyfaller.DrawPos.InBounds(map)`** —— 导弹逻辑位置仍在地图矩形内；**飞出边界后**为假，**尾焰与持续 Effecter 会停止**（即使尚未 `Destroy` 前的极短窗口也可能已不可见）。
- **`ticksSinceSpawn >= delayTicks`**
- **`parent.MapHeld == Find.CurrentMap`** —— **玩家当前查看的地图必须是导弹所在地图**，否则不播特效并清理 Effecter。

因此：**切到别的地图、或导弹 `DrawPos` 已出界**，都会**掐断**尾焰；这与「世界阶段无 Fleck」的设计一致。

### 5.4 `trueDrawPos` / `trueRotation` 与贴图一致

`ScorerProjectile.DrawAt`（`DMSE/Source/DMSE/ScorerProjectile.cs`）流程要点：

1. 调用 **`base.DrawAt`**（原版会算一次 `drawLoc` + `extraRotation` 并画贴图）。
2. 再调用 **`GetDrawPositionAndRotation(ref drawLoc, out num)`** 叠加 DMSE 的 **东西向 `zPositionCurve`** 与 **`rotationCurve`**。
3. **再次 `Graphic.Draw(..., num)`** 覆盖绘制导弹图。
4. **`trueDrawPos = drawLoc`**，**`trueRotation = Rotation.AsAngle + num`**。

故 **Comp 里所有依赖 **`trueDrawPos` / `trueRotation`** 的 Fleck** 与**最终导弹sprite的平面位置、合成转角一致**，而不是仅用 `DrawPos`（原版加速位移后的中心）。

### 5.5 `ThrowExhaust`：尾焰与烟的算法细节

方法签名：**`ThrowExhaust(Vector3 drawPos, float rotation, float evaluate, float speed)`**。其中 **`evaluate`** 即上一节的 **`num`**，约从 **`delayTicks/(300+40)≈0.118`** 增长到接近 **1**（`ticksToDiscard` 取 XML **300**、`delayTicks` **40**）。

**喷口偏移 `vector`**

- **`vector = (sin(rotation°), 0, cos(rotation°)) * offsetY`**，默认 **`offsetY = -1.5`**（`CompProperties_EffecterColdLaunch`）。即在水平面内沿机头反方向偏移，把粒子spawn点挪到**喷管一侧**，避免与弹体中心重叠。

**密度门控 `num`（与参数名重复的局部变量）**

- **`num = Clamp01(1f - (evaluate + 0.1f))`**：随飞行进度 **`evaluate` 增大**，该系数**单调下降**，尾焰整体**变弱**（末期更淡）。

**曲线采样**

- **`num2 = ExhaustCurve.Evaluate(evaluate)`** → 火焰**基准尺度**随进度变化（XML：初期约 2 → 0.1 处峰值 8 → 中后期回落）。
- **`num3 = SmokeCurve.Evaluate(evaluate)`** → 烟的基准尺度（XML：0 处 12 → 中期 9 → 末 2）。

**外层循环：`for (i = 0; i < 3; i++)`**  
每 Tick **3 组**随机种子不同的批次，增加体积感。

**火焰 Fleck（`ExhaustFleck`：如 `DMS_Fleck_RocketFlame`）**

- **`num5 = Gaussian(num2, 1f) * num`** → **`scale`**。
- **`velocityAngle = rotation + Rand(-1,1)*5°`**。
- **`velocitySpeed = Clamp01(num2 - num5) * speed`**：尺度与曲线中心偏差越大，径向速度分量越大，形成**向外扩散**感。
- **`solidTimeOverride = 0.4f * (num + num6)`**，**`targetSize = num5 * num * 3f`**。
- 每个批次：**1 个主 Fleck + 沿 `vector/2` 再叠 **5** 次同数据递增位置**，共 **6 个火焰 Fleck/批次 × 3 批次 = 18 个火焰 Fleck/Tick**（数量级上很重，属**高粒子**配置）。

**烟 Fleck（`SmokeFleck`：如 `Smoke`）**

- 每批次 **2** 次内层循环：
  - 角度 **`num7 = num4 * num * 180 - 180`**，再叠加高斯抖动；**`velocitySpeed`**、**`rotationRate`** 与 **`scale`** 耦合，**`solidTimeOverride`** 与烟团尺度相关。
- 每 Tick 烟 Fleck 为 **3 批次 × 2（内层 `k`）= 6** 个（若配置 `SmokeFleck`）；与火焰合计约 **24** 个 Fleck/Tick，负载较高。

**额外条件**：**`skyfaller.Position.ShouldSpawnMotesAt(map, true)`** 为假时**整函数提前返回**，该格不生成任何本方法内的 Fleck。

### 5.6 音效 Def（`DMSE_Sound.xml`）

- **`DMSE_Missile_Flight`**：**`CompEffecterColdLaunch`** 的 **`ignitionSound`**，**`muteWhenPaused`** 为 true；**`distRange` 0~200**，**`volumeRange` 20~30**，**`context` MapOnly**。在 **`delayTicks`** 当帧与 **`trueDrawPos`** 绑定播放。
- **`DMSE_Missile_Shot`**：定义了 **`DMSE/Missile_Leaving`**  clip 与 **`pitchRange` 1~1.5**；在 DMSE 仓库内**未检索到**对该 Def 的引用，可能预留给其它武器或未来发射架音效；**巡航导弹升空链路当前以 `DropPod_Leaving` + `DMSE_Missile_Flight` 为主**。

### 5.7 再入段 `DMSE_Incoming_CruiseMissile` 的视听要点

XML 摘要：**`rotateGraphicTowardsDirection`** 为 true，下落中贴图朝向速度方向；**`shadowSize` (3,3)** 较升空略大；**`speed`** 为 1；落地时由原版 **`Skyfaller.Impact`** 读取 **`explosionRadius`**、**`explosionDamage`** 等做**爆炸与屏幕震动**（若配置）。**无** `CompEffecterColdLaunch`，尾焰逻辑仅存在于**升空** ThingDef。

### 5.8 模组侧调参建议（针对 DMSNF）

- **尾焰过密 / 过稀**：优先改 **`ThrowExhaust` 外层 `i < 3`** 或内层 **5 次位移叠加**（需改代码），或在 XML 收窄 **`ExhaustCurve`** 峰值。
- **点火与机体不同步**：检查 **`delayTicks`** 与 **`anticipationSoundTicks`** 的组合；需要「先扬尘再出声」可拉大 **`delayTicks`**。
- **复制到非 `ScorerProjectile` 的 Skyfaller**：必须自行提供 **`trueDrawPos`/`trueRotation`** 等价字段，或改写 Comp 使用 **`DrawPos`** 与 **`angle`**。
- **`evaluate` 与 `TimeInAnimation`**：Comp 使用 **`ticksSinceSpawn/(ticksToDiscard+delayTicks)`**，而 Skyfaller 绘制使用 **`ticksToImpact/LeaveMapAfterTicks`**；两者分母均含 300 tick 量级但**分子起点不同**（一个从全存档 tick 计数、一个从离图计数），曲线采样会有**轻微相位差**，极致对齐时可统一公式。

---

## 6. 世界阶段：轨迹与图标（`ScorerProjectile_WorldObject`）

源码：`DMSE/Source/DMSE/ScorerProjectile_WorldObject.cs`。

- **`DrawPos`**：**`Vector3.Slerp(Start, End, traveledPct)`**，其中 **`Start`/`End`** 为 **`Find.WorldGrid.GetTileCenter(initialTile/destinationTile)`** —— **球面大圆插值**，与世界地图其它航行物体视觉一致。
- **`TraveledPctStepPerTick`**：与起止点 **球面距离** 成反比（常数 **`0.00025f / SphericalDistance`**），距离越远每 tick 进度增量越小，避免极远目标一瞬抵达。
- **`TickInterval`**：累加 **`traveledPct`**，**`>= 1`** 时调用 **`Arrived()`**。
- **图标**：`WorldObjectDef` 中 **`rotateGraphicWhenTraveling`**、**`expandingIcon`** 等；类中覆写 **`ExpandingIconRotation`**（用 UI 投影计算朝向）、**`ExpandingIconFlipHorizontal`** 等。

---

## 7. 到达目标：再入与玩法（`Arrived`）

**`Arrived`** 主要逻辑（同一文件）：

1. 若 **`destinationTile`** 上存在非敌对派系等，可能触发 **`TryAffectGoodwillWith`**（使关系敌对）。
2. **`GetOrGenerateMapUtility.GetOrGenerateMap(destinationTile, ...)`** 取得目标地图。
3. **`GameComponent_MissileEngage`** 记录该地图时间戳（与警报等配合）。
4. **暂停**、**镜头跳转**目标地图。
5. **`Targeter.BeginTargeting`**：玩家在地图上选格 **`SkyfallerMaker.SpawnSkyfaller(skyfallerIncoming ?? MeteoriteIncoming, cell, map)`**；取消则用地图中心等默认位置。
6. **`Destroy()`** 销毁世界导弹物体。

**再入 Skyfaller** 的爆炸、阴影、速度等完全由 **`DMSE_Incoming_CruiseMissile`** 的 **`skyfaller`** 节点定义（如 **`explosionRadius`**、**`explosionDamage`**）。

---

## 8. 与 DMSNF 开发的对应关系（简要）

| 主题 | DMSE 做法 | 可借鉴点 |
|------|-----------|----------|
| 离图接力 | 自定义 **`Skyfaller` 子类** 覆写 **`LeaveMap`**，注册 **专用 `WorldObject`** | 与运输舱 **`FlyShipLeaving`** 不同的「轻量世界物体」方案 |
| 地图轨迹 | **`reversed` + `ticksToDiscardInReverse` + 曲线** | 控制「飞出屏幕」用时与手感 |
| 特效对齐 | Comp 读 **`trueDrawPos` / `trueRotation`** | 曲线 Skyfaller 若改绘制，需同步维护用于 Fleck 的参考位姿 |
| 世界航线 | 自写 **`Slerp` + `traveledPct`** | 不依赖 **`TravellingTransporters`** 亦可实现点对点航行 |
| 再入 | 第二套 **ThingDef Skyfaller**（incoming） | 与 DMSNF `DMSNF_RocketSkyfallers.xml` 中离港/入轨分工类似 |

若需与原版运输舱升空对比，可一并阅读 **`../TransportPod,Shuttle,DMSNF_Rockets机制与实现.md`** 第 4.1 节（**`DropPodLeaving`** 为 **`Decelerate`**，DMSE 巡航导弹升空为 **`Accelerate`**，二者 **`reversed` 时间轴相同但位移公式不同**）。

---

## 9. 参考文件清单（DMSE）

| 路径 | 说明 |
|------|------|
| `Source/DMSE/CompScorer.cs` | 发射 |
| `Source/DMSE/ScorerProjectile.cs` | 离图、绘制、位姿 |
| `Source/DMSE/ScorerProjectile_WorldObject.cs` | 世界航行、到达 |
| `Source/DMSE/CompEffecterColdLaunch.cs` | 尾焰与烟 |
| `Source/DMSE/CompProperties_EffecterColdLaunch.cs` | Comp 属性 |
| `Source/DMSE/GameComponent_MissileEngage.cs` | 全局计时（与导弹交战相关） |
| `1.7/Defs/ThingDefs_Buildings/DMSE_Security_Missile.xml` | 建筑、升空/来袭/世界 Def |
| `1.7/Defs/DMSE_Sound.xml` | 导弹音效 |

原版：`Source/RimWorld/Skyfaller.cs`（**`reversed` 分支**、**`LeaveMap`**、**`TimeInAnimation`**、**`LeaveMapAfterTicks`**）。
