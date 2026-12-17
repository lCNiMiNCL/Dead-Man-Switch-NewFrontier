# DMSNF AutoFacilities 自动化设施简介

本文档介绍 DMSNF 的 **AutoFacilities** 模块：无需人工操作的自动化生产设施（自动深钻井、燃料钻井等）的实现方式，以及与 **Retrofit** 改造系统的兼容设计。

**电力与蓄能**：设施是否运转由 **内置蓄能缓冲**（`CompPowerBuffer`）与 **`CompRefuelable` 燃料** 共同决定，**不再**以 `CompPowerTrader.PowerOn` 单独作为“能否充电”的可靠条件（见 [§2](#2-蓄能缓冲comppowerbuffer)）。当前门控为 **`manualRunEnabled && chargeTicks > 0`**：玩家可通过通用 Gizmo 手动启停；启用后才推进自动逻辑与耗材消耗。蓄能耗尽后会 **锁定**，仅在原版 **`PowerNet`** 上检测到 **有蓄电池储电** 或 **净发电大于零** 时解锁并允许再次充电；检视除剩余秒数外，锁定中会显示 **`DMSNF_AutoFacility_BufferLocked`**。钨钢余量仍由 **`CompRefuelable`** 提供。

**绘制**：`DMSNF_Fueldrillingwell` 与 `DMSNF_DeepDrill_Auto` 使用 **`Building_AutoFacilityBuffered`**，在建筑上绘制黄/灰充能条（风格对齐 DMSL 频段增幅装置）。

---

## 1. 模块概览

| 内容 | 说明 |
|------|------|
| **位置** | `Source/DMSNF/AutoFacilities/`、`Source/DMSNF/CompProperties/`（`CompProperties_PowerBuffer`） |
| **用途** | 为「非工作台」类建筑提供「**蓄能可用** + **有燃料（若配置）**」即自动运行的能力；燃料钻井另支持定时产出 |
| **依赖** | 原版 `CompDeepDrill`（自动矿机）、`CompPowerTrader`、`CompRefuelable`；可选 `CompRetrofittable` |
| **性能** | Tick 内以简单算术与本地缓存为主；与 Retrofit 的对接采用**事件驱动缓存**，无每 tick 跨组件查询；详见 [§10](#10-可靠性与性能实现要点) |

当前设施逻辑与辅助类型：

1. **蓄能缓冲（`CompPowerBuffer`）**：每 60 tick 更新充能与动态耗电；**太阳耀斑**期间不充电且缓冲泄放；蓄能归零 **锁定**，用 **`PowerNet.CurrentStoredEnergy` / `CurrentEnergyGainRate`** 判定解锁（无 mod 侧遍历全图）。
2. **自动深钻井（`CompAutoMiner`）**：挂在带 `CompDeepDrill` 的建筑上，自动推进钻探并产出矿物/基岩。
3. **燃料产出器（`CompFuelAndPowerSpawner`）**：在蓄能可用且有燃料时按间隔倒计时并生成指定物品（如化合燃料）。

---

## 1.1 蓄能机制结构（仅结构说明）

### 配置层（Defs/XML）

- 主要挂载点：
  - `1.7/Defs/Things_buildings/DMSNF_Production.xml`（AutoFacilities 场景）
  - `1.7/Defs/Things_buildings/DMSNF_DronePlatform.xml`（MechCharger 场景）
- 典型组合（以 AutoFacilities 为例）：
  - `CompProperties_Power`（`basePowerConsumption=0`）
  - `DMSNF.CompProperties_PowerBuffer`（功率档位与缓冲参数）
  - 业务组件（如 `CompProperties_FuelAndPowerSpawner` / `CompProperties_AutoMiner`）
- 使用 `thingClass=DMSNF.Building_AutoFacilityBuffered` 的建筑会显示蓄能条。

### 参数层（Properties）

- 核心参数定义位于：`Source/DMSNF/CompProperties/CompProperties_PowerBuffer.cs`
- 当前字段：
  - 功率相关：`powerChargingWatts`、`powerFullWatts`
  - 满电策略：`consumePowerWhenFull`（是否在满电后继续按 `powerFullWatts` 耗电）
  - 缓冲相关：`maxChargeTicks`、`chargePerUpdate`、`drainPerUpdate`
  - 解锁相关：`unlockGraceUpdates`
- `compClass` 绑定到 `CompPowerBuffer`。
- 参数建议区间（便于 Def 调参）：
  - `maxChargeTicks > 0`（建议 `60000~240000`）
  - `chargePerUpdate > 0`、`drainPerUpdate > 0`（建议 `10~240`）
  - `unlockGraceUpdates >= 0`（建议 `0~10`）
  - `CompProperties_AutoMiner.tickInterval > 0`（建议 `30/60/120`）
  - `CompProperties_FuelAndPowerSpawner.checkIntervalTicks > 0`、`spawnIntervalTicks > 0`、`spawnCount > 0`
- 运行时会在 `PostSpawnSetup` 对异常值输出一次 `Log.Warning`（开发期快速暴露错配 Def）。

### 运行层（Core Runtime）

- 核心逻辑位于：`Source/DMSNF/AutoFacilities/CompPowerBuffer.cs`
- 关键职责：
  - 每 `60 tick` 更新蓄能状态与功率请求
  - 管理蓄能值与锁定状态（含可选解锁宽限）
  - 提供通用手动启停 Gizmo 与存档持久化开关
  - 通过 `AllowWork` 向业务组件暴露“是否可工作”
  - 动态写入 `CompPowerTrader.PowerOutput`
  - 在充电档/满电档与 `CompRetrofittable` 功耗因子联动

### 表现层（UI）

- 视觉绘制位于：`Source/DMSNF/AutoFacilities/Building_AutoFacilityBuffered.cs`
- 绘制参数扩展位于：`Source/DMSNF/AutoFacilities/ModExtension_PowerBufferBarDraw.cs`
- 条形填充比例取自 `ChargeTicks / MaxChargeTicks`。
- 条形尺寸/偏移由 `ModExtension_PowerBufferBarDraw` 参数化提供。

### 业务消费层（Work Gate）

- 典型消费点：
  - `Source/DMSNF/AutoFacilities/CompFuelAndPowerSpawner.cs`
  - `Source/DMSNF/AutoFacilities/Comp_AutoMiner.cs`
  - `Source/DMSNF/AutoFacilities/HarmonyPatches/AutoMiner.cs`
  - `Source/DMSNF/MechCharger/HarmonyPatches_MechCharger.cs`
- 共同门控语义：基于 `buffer.AllowWork` 判断“缓冲是否可用”。

---

## 2. 蓄能缓冲（CompPowerBuffer）

设计思路与 DMSL `CompBandwidthAmplifierBuffer` 一致：XML 中 `CompProperties_Power` 的 **`basePowerConsumption` 为 0**，真实耗电由缓冲 Comp 写入 **`CompPowerTrader.PowerOutput`（负值）**。

### 2.1 工作门控（与自动设施共用）

| 手动开关 | 蓄能 | 燃料 | 是否运转 |
|------|------|------|----------|
| 开 | > 0 | 有 | 是 |
| 开 | > 0 | 无 | 否 |
| 开 | 0 | 任意 | 否 |
| 关 | 任意 | 任意 | 否 |

新建建筑蓄能为 0 时默认 **锁定**；解锁后且满足下方 **充电条件** 方可充至大于零并开始自动工作。`PostSpawnSetup` 会基于当前 `chargeTicks` 做一次锁状态纠偏，确保运行态一致。

- 检视提示采用互斥优先级：**手动关停（红色）** > 蓄能/燃料不足 > 运转中。

### 2.2 锁定、电网与充电条件（防「空网假通电」）

- **锁定**：蓄能在泄放分支中降至 **0** 时置 **`bufferLocked = true`**。锁定期间 **不增加** 蓄能（即使 `PowerOn` 为 true）。
- **解锁**：每 60 tick 在更新充能前调用 **`TryUnlockIfLocked`**。默认若 **`bufferLocked`** 且原版 **`PowerNet`** 上 **`CurrentStoredEnergy() > ε`** **或** **`CurrentEnergyGainRate() > ε`**，立即解锁。若 Def 设置了 **`unlockGraceUpdates`**，则需连续满足供电条件 N 个更新周期后才解锁（宽松解锁可调）。
- **允许充电**：**非锁定** 且 **`CompPowerTrader.PowerOn`** 且 **非太阳耀斑** 且 **上述 `PowerNet` 能量判定为真**。不在 mod 中遍历全图电池；代价为每设施每 60 tick 至多两次与原版相同的电网聚合计算。

**说明**：原版 **`PowerNet.CanPowerNow(CompPowerTrader)`** 在 **`PowerOutput == 0`**（零瓦需求）时可能对空网仍返回 true，故 **不**单独用作「电网有能量」判据。

### 2.3 数值与节奏

- **充能**：满足 **§2.2** 充电条件时，每 **60 tick** 增加 **`chargePerUpdate`** 单位（Def 可配）。
- **泄放**：不满足充电条件时，每 **60 tick** 减少 **`drainPerUpdate`**（Def 可配）。
- **上限**：缓冲上限由 **`maxChargeTicks`** 配置（Def 可配，默认等价旧版 48 游戏小时）。
- **耗电**：可充电时请求 **`powerChargingWatts`**；已满时请求 **`powerFullWatts`**；否则为 **0**。
- **改造联动**：两档耗电都会叠加 Retrofit 因子（基础瓦数 + 基础×档位乘数 + 固定偏移，并 clamp 到 `>= 0`）。

建筑 Def 中在 **`CompProperties_PowerBuffer`** 配置 `powerChargingWatts` / `powerFullWatts` / `maxChargeTicks` / `chargePerUpdate` / `drainPerUpdate` / `unlockGraceUpdates`。

### 2.4 检视与存档

- **`CompInspectStringExtra`**：翻译键 **`DMSNF_AutoFacility_BufferDuration`**（基于结算节奏换算的预计可用时长）；锁定且蓄能为 0 时另 **`DMSNF_AutoFacility_BufferLocked`**。
- **`PostExposeData`**：字段 **`chargeTicks`**、**`bufferLocked`**、**`manualRunEnabled`**（缺省 `true`）。

---

## 3. 建筑绘制（Building_AutoFacilityBuffered）

- 继承 **`Building`**，在 **`DrawAt`** 中于基类绘制之后调用 **`GenDraw.DrawFillableBar`**，填充比例 = `ChargeTicks / MaxChargeTicks`。
- 条宽与中心偏移改为由 **`ModExtension_PowerBufferBarDraw`** 参数化，避免按 `defName` 硬编码分支。

---

## 4. 自动深钻井（CompAutoMiner）

### 4.1 职责与前置条件

- **职责**：在满足「**蓄能可用** + **有燃料**」的前提下，按 `tickInterval` 推进工作量，达到 10000 时产出一份资源；并维护目标格、进度与检视说明。
- **前置条件**：必须存在 `CompDeepDrill`；通常还有 `CompPowerTrader`、`CompRefuelable`、**`CompPowerBuffer`**。

### 4.2 核心逻辑简述

- **Tick**：`GenTicks.TicksGame % tickInterval == 0` 时执行 `DoAutoWork`；在此前若 `CanWorkCheck()` 通过，则每 tick `Notify_UsedThisTick()`（与 `consumeFuelOnlyWhenUsed` 等配合）。
- **蓄能**：`bufferComp != null && bufferComp.AllowWork`。
- **工作量与产出**：Retrofit 使用 `cachedWorkSpeedMult`。
- **耗尽自禁**：深钻区域资源耗尽后 `OnDeepResourceDepleted` 自禁矿机（红色禁止标记）并停机；玩家解除禁止后回退开采基岩。

### 4.3 扫描范围

- 当前实现为 **半径 9 格 `GenRadial.RadialCellsAround`**（与 Def `specialDisplayRadius=9`、翻译键「扫描半径9格」一致）。

### 4.4 XML（CompProperties_AutoMiner）

| 属性 | 含义 | 典型值 |
|------|------|--------|
| `autoWorkSpeed` | 每 tick 推进工作量（基准 10000） | 6.13 |
| `yieldFactor` | 产量系数 | 0.9 |
| `tickInterval` | 工作结算间隔（tick） | 60 |

> 说明：`DMSNF_CompactAirtightRecharger -> DMSNF_CompactRecharger` 为开发期命名收敛，不承诺旧档无缝兼容。

### 4.5 待机检视（翻译键）

- **`DMSNF_AutoFacility_IdleNoBuffer`**：蓄能不足。
- **`DMSNF_AutoFacility_IdleNoFuel`**：缺少燃料。
- **`DMSNF_AutoFacility_IdleNoBufferAndFuel`**：两者皆无。

---

## 5. 燃料产出器（CompFuelAndPowerSpawner）

### 5.1 职责与前置条件

- **职责**：在「**蓄能可用** + **有燃料**」时，按 `checkIntervalTicks` 扣减产出倒计时；归零则生成 `thingToSpawn`，数量为 **`spawnCount * cachedOutputMult`**（Retrofit 产出加成）。
- **燃料**：当 `hasElectricity && HasFuel` 时每 tick **`Notify_UsedThisTick()`**（XML 使用 **`consumeFuelOnlyWhenUsed`**，仅在运转时消耗钨钢）。此处 **`hasElectricity`** 表示 **`bufferComp.AllowWork`**。

### 5.2 核心逻辑简述

- **Tick**：先处理燃料通知；再在 `GenTicks.TicksGame % checkInterval == 0` 时检查蓄能与燃料，用 `GetEffectiveTickDelta()` 扣减 `ticksUntilSpawn`；扣减后 **`ticksUntilSpawn` 钳制为 ≥ 0**。
- **Retrofit**：`RecalculateCaches()` 维护 `cachedTickMult`（周期）与 `cachedOutputMult`（单次产出数量）；在 `PostSpawnSetup` 与 **`"retrofitted"`** 信号时刷新。
- **初始化顺序兜底**：`CompRetrofittable` 会在自身 `PostSpawnSetup` 的 `RecacheStats()` 之后补发一次 **`"retrofitted"`**，用于覆盖「Spawner 先初始化」场景，确保读档/首次生成后缓存与当前改造一致。
- **检视时间**：`NextSpawnedItemIn` 直接基于当前真实剩余 `ticksUntilSpawn` 显示，不再做离散上取整补偿。
- **Dev 日志入口**：Spawner 侧仅保留推进/完成批次按钮；跨组件状态统一通过 `CompPowerBuffer` 的快照按钮获取。

### 5.3 XML（CompProperties_FuelAndPowerSpawner）

| 属性 | 含义 | 典型值 |
|------|------|--------|
| `thingToSpawn` | 产出 Def | Chemfuel |
| `spawnCount` | 每次基础数量 | 150 |
| `spawnIntervalTicks` | 倒计时重置间隔（tick） | 60000 |
| `writeTimeLeftToSpawn` | 主检视是否显示「下次产出」时间 | true |
| `checkIntervalTicks` | 内部结算步长（tick）；扣减量会乘 Retrofit 速度倍率 | 60 |

---

## 6. Harmony 补丁（AutoMiner）

- **文件**：`HarmonyPatches/AutoMiner.cs`，`Harmony` ID：`DMSNF.AutoMiner`。
- **Patch**：`CompDeepDrill.CanDrillNow` **Postfix**——若建筑带 `CompAutoMiner` 且 **`CompRefuelable` 无燃料** 或 **`CompPowerBuffer` 蓄能不可用**，则 **`false`**，避免殖民者被派来手动钻而逻辑与自动设施不一致。
- **启动自检**：`PatchAll` 之后对 `CanDrillNow` 调用 `Harmony.GetPatchInfo`，若未检测到本 ID 的 Postfix，则 **Log.Warning**（提示可能与其它 Mod 的 Harmony 冲突）。

---

## 7. 与 Retrofit 的兼容（事件驱动缓存）

### 7.1 原则

改造安装/拆除时发送 **`"retrofitted"`**；`CompRetrofittable` 在初始化/读档（`PostSpawnSetup`）后也会补发一次该信号。各组件在初始化与该信号下重算缓存，Tick 内只做乘法。



### 7.2 实现对照



| 组件 | 缓存 | 更新时机 | 用途 |

|------|------|----------|------|

| CompAutoMiner | `cachedWorkSpeedMult` | `PostSpawnSetup`、`ReceiveCompSignal("retrofitted")` → `RecalculateWorkSpeedMult()` | 工作量乘算 |

| CompFuelAndPowerSpawner | `cachedTickMult`、`cachedOutputMult` | `PostSpawnSetup`、`ReceiveCompSignal("retrofitted")` → `RecalculateCaches()` | 周期扣减、单次产出数量 |



`RecalculateCaches()` 中：`cachedTickMult` 来自 `1 + GetWorkSpeedFactor()`，`cachedOutputMult` 来自 `1 + GetOutputFactor()`，并带下限保护。



---



## 8. 建筑 Def 与燃料配置要点（DMSNF_Production.xml）



- **燃料钻井（`DMSNF_Fueldrillingwell`）**：`thingClass` 为 **`DMSNF.Building_AutoFacilityBuffered`**；`CompProperties_Power` 的 **`basePowerConsumption` 为 0**；**`CompProperties_PowerBuffer`**（`powerChargingWatts=1800` / `powerFullWatts=1200`）；`CompProperties_FuelAndPowerSpawner`、`CompProperties_Refuelable` 且 **`consumeFuelOnlyWhenUsed`**；功率请求为 **1800W（可充电且未满）/1200W（缓冲满）/0W（不可充电）**；充电需 **`PowerOn`**、非耀斑且 **`PowerNet`** 上有储电或净发电（见 [§2.2](#22-锁定电网与充电条件防空网假通电)）。

- **自动钻井矿机（`DMSNF_DeepDrill_Auto`）**：同上；`CompProperties_PowerBuffer` 为 **`powerChargingWatts=800` / `powerFullWatts=500`**；功率请求为 **800W（可充电且未满）/500W（缓冲满）/0W（不可充电）**；并包含 `CompProperties_AutoMiner`；`CompProperties_Refuelable` 使用 **`consumeFuelOnlyWhenUsed`**。



---



## 9. 文件索引



| 类型 | 路径 |

|------|------|

| CompAutoMiner | `Source/DMSNF/AutoFacilities/Comp_AutoMiner.cs` |

| CompFuelAndPowerSpawner | `Source/DMSNF/AutoFacilities/CompFuelAndPowerSpawner.cs` |

| CompPowerBuffer | `Source/DMSNF/AutoFacilities/CompPowerBuffer.cs` |

| Building_AutoFacilityBuffered | `Source/DMSNF/AutoFacilities/Building_AutoFacilityBuffered.cs` |

| CompProperties_AutoMiner | `Source/DMSNF/CompProperties/CompProperties_AutoMiner.cs` |

| CompProperties_FuelAndPowerSpawner | `Source/DMSNF/CompProperties/CompProperties_FuelAndPowerSpawner.cs` |

| CompProperties_PowerBuffer | `Source/DMSNF/CompProperties/CompProperties_PowerBuffer.cs` |

| Harmony（CanDrillNow） | `Source/DMSNF/AutoFacilities/HarmonyPatches/AutoMiner.cs` |

| 建筑 Def | `1.7/Defs/Things_buildings/DMSNF_Production.xml` |

| 翻译键 | `1.7/Languages/ChineseSimplified/Keyed/DMSNF_AutoFacilities_Keys.xml`、`1.7/Languages/English/Keyed/DMSNF_AutoFacilities_Keys.xml` |



与 Retrofit 的通用约定见 [Implementation_Guide.md](Implementation_Guide.md) 第 1 节。



---



## 10. 可靠性与性能（实现要点）



本节描述当前代码中为**可诊断性**、**数值安全**与 **Tick 开销**做的实现选择（对应 `CompAutoMiner`、`CompFuelAndPowerSpawner`、`CompPowerBuffer` 与 `HarmonyPatches/AutoMiner.cs`）。



### 10.1 `CompDeepDrill.lastUsedTick`（自动矿机）



- **绑定方式**：启动时用 `HarmonyLib.AccessTools.Field` 校验 `lastUsedTick` 存在且为 `int`，再通过 **`AccessTools.FieldRefAccess<CompDeepDrill, int>(FieldInfo)`** 生成字段写入委托；**不再**每 tick 使用 `FieldInfo.SetValue`。

- **失败行为**：若字段缺失或 `FieldRefAccess` 失败，**Log.Error** 并跳过写入。

- **运行时**：`MarkDeepDrillUsedThisTick` 仅在绑定成功时执行赋值。



### 10.2 扫描策略（半径 9 格）

- `CompAutoMiner` 与资源耗尽联动均使用半径 9 格扫描（`GenRadial.RadialCellsAround`，与 Def `specialDisplayRadius=9` 一致），`cachedScanCells` 缓存避免重复分配。



### 10.3 燃料产出倒计时



- 每次扣减 `ticksUntilSpawn` 后 **`Mathf.Max(0, ticksUntilSpawn)`**，防止极端 Retrofit 倍率导致长时间负值。



### 10.4 检视字符串（`CompAutoMiner`）



- 使用 **`StringBuilder`** 拼接多行检视文本；**不**重复输出燃料余量（由 `CompRefuelable` 负责），避免与原版燃料 UI 重复。



### 10.5 蓄能缓冲

- 充能与功率请求均每 **60 tick** 更新；蓄能归零 **锁定**，解锁与充电门控使用原版 **`PowerNet.CurrentStoredEnergy` / `CurrentEnergyGainRate`**，避免 **0 瓦** 时误判 **`PowerOn`** 与空网白嫖充电。



### 10.6 Harmony Postfix 自检



- 见 [§6](#6-harmony-补丁autominer)。



---

## 11. 自动燃料钻井开工钻探期（DrillCommission）

自动燃料钻井 `DMSNF_Fueldrillingwell` 新增三段式开工流程：

1. **AwaitingMaterial**：建成后需要 100 钢铁；由 `WorkGiver_DeliverDrillMaterial` / `JobDriver_DeliverDrillMaterial` 搬运并消耗钢铁。
2. **Drilling**：材料到位后进入 180000 tick（3 游戏日）钻探期；期间 `Patch_FuelSpawner_RespectCommission` 拦截 `CompFuelAndPowerSpawner.CompTick`，不产出燃料、不消耗钨钢；钻探需要 `CompPowerBuffer.AllowWork`，断电暂停且进度保留。
3. **Complete**：钻探完成后解除产出封锁，并通过 `CompFuelAndPowerSpawner.ResetSpawnTimerAfterCommission()` 重置首批产出倒计时。

相关文件：

| 类型 | 文件 |
|---|---|
| 状态机 / 条绘制 / 存档 | `Source/DMSNF/AutoFacilities/CompDrillingCommission.cs` |
| 组件参数 | `Source/DMSNF/AutoFacilities/CompProperties_DrillingCommission.cs` |
| 搬运工作分配 | `Source/DMSNF/AutoFacilities/WorkGiver_DeliverDrillMaterial.cs` |
| 搬运 JobDriver | `Source/DMSNF/AutoFacilities/JobDriver_DeliverDrillMaterial.cs` |
| JobDef | `1.7/Defs/JobDefs/DMSNF_Jobs.xml` |
| WorkGiverDef | `1.7/Defs/WorkGiverDefs/DMSNF_WorkGivers.xml` |
| Harmony 补丁 | `Source/DMSNF/AutoFacilities/Patch_FuelSpawner_RespectCommission.cs`，由 `AutoMiner.PatchAll` 统一注册 |
