# DMSNF Space Project 科技树设计确认稿

> 状态：骨架已确认，待拆分为正式 Def 与代码实现。  
> 目标版本：RimWorld 1.6。  
> 开发分支：`SpaceProject`。  
> 核心原则：航天科技树只使用原版 RimWorld Core 科技作为跨页前置，不使用 `DMS_MechBasis`，不使用任何 DLC 科技。

---

## 0. 命名修正

原“早期科学”节点正式改名为：

- **早期航天科学**

对应英文 `defName` 建议：

- `DMSNF_SP_EarlyAerospaceScience`

---

## 1. 三阶段总骨架

```text
第一阶段：电力时期
  Electricity ──> 基础推进器 ──> 基础箭体与分离 ──> 基础控制与气动 ─┐
  Batteries   ──> 基础电力与探测 ────────────────────────────────────┤
                                                                    └─> 早期航天科学
  发动机试车 / 探空火箭发射 ──> 航天数据 ──────────────────────────────┘

第二阶段：微电子时期
  MicroelectronicsBasics + 早期航天科学
        ├─> 中级推进系统
        ├─> 高级结构对接
        ├─> 高级电子与电力
        └─> 高级气动与载具

  高级结构对接 + 高级电子与电力 + TransportPod
        └─> 卫星与深空科学

第三阶段：精密装配时期
  Fabrication / AdvancedFabrication / MultiAnalyzer
        ├─> 尖端核动力与推进
        ├─> 超大型与精密结构
        └─> 高超音速与尖端气动

  上述三项 + 多种终极试验活动 + 大量航天数据
        └─> 实验科学
```

---

## 2. 节点总表

以下 `baseCost`、坐标、数据门槛均为草案，后续可按测试结果调整。

### 2.1 第一阶段：电力时期

| 节点 | 建议 defName | 建议前置 | Core 咬合 | 航天数据要求 |
|---|---|---|---|---|
| 基础推进器 | `DMSNF_SP_BasicPropulsion` | 无 | `Electricity` | 无 |
| 基础箭体与分离 | `DMSNF_SP_BasicAirframeSeparation` | 基础推进器 | 无 | 无 |
| 基础控制与气动 | `DMSNF_SP_BasicControlAerodynamics` | 基础箭体与分离 | 无 | 无 |
| 基础电力与探测 | `DMSNF_SP_BasicPowerDetection` | 基础箭体与分离 | `Batteries` | 无 |
| 早期航天科学 | `DMSNF_SP_EarlyAerospaceScience` | 基础控制与气动 + 基础电力与探测 | 无 | 少量数据 + 发动机试车活动 |

### 2.2 第二阶段：微电子时期

| 节点 | 建议 defName | 建议前置 | Core 咬合 | 航天数据要求 |
|---|---|---|---|---|
| 中级推进系统 | `DMSNF_SP_IntermediatePropulsion` | 早期航天科学 | `MicroelectronicsBasics` | 改进型：定量数据 |
| 高级结构对接 | `DMSNF_SP_AdvancedDocking` | 中级推进系统 | 无 | 可选少量数据 |
| 高级电子与电力 | `DMSNF_SP_AdvancedElectronicsPower` | 中级推进系统 | `MicroelectronicsBasics` | 可选少量数据 |
| 高级气动与载具 | `DMSNF_SP_AdvancedAerodynamicsVehicles` | 中级推进系统 | 无 | 可选飞行试验数据 |
| 卫星与深空科学 | `DMSNF_SP_SatelliteDeepSpaceScience` | 高级结构对接 + 高级电子与电力 | `TransportPod` | 全新构型：指定活动 + 定量数据 |

### 2.3 第三阶段：精密装配时期

| 节点 | 建议 defName | 建议前置 | Core 咬合 | 航天数据/活动要求 |
|---|---|---|---|---|
| 尖端核动力与推进 | `DMSNF_SP_AdvancedNuclearPropulsion` | 中级推进系统 + 卫星与深空科学 | `Fabrication` / `AdvancedFabrication` | 核发动机试车 + 大量数据 |
| 超大型与精密结构 | `DMSNF_SP_SuperlargePrecisionStructures` | 高级结构对接 | `AdvancedFabrication` / `MultiAnalyzer` | 重型火箭试射 + 大量数据 |
| 高超音速与尖端气动 | `DMSNF_SP_HypersonicAerodynamics` | 高级气动与载具 | `AdvancedFabrication` | 高超音速试飞 + 大量数据 |
| 实验科学 | `DMSNF_SP_ExperimentalScience` | 上述三个节点 | `AdvancedFabrication` / `MultiAnalyzer` | 多种终极活动 + 全阶段最高数据 |

---

## 3. 研究页与父节点

### 3.1 新研究页

建议新增：

- `ResearchTabDef`
  - `defName`：`DMSNF_SpaceProjectTab`
  - `label`：DMSNF Space Project
  - `generalTitle`：DMSNF 航天计划
  - `generalDescription`：描述 DMSNF 的火箭、探空、轨道应用与深空探索路线
  - `visibleByDefault`：`true`

### 3.2 新抽象父节点

建议新增：

- `ResearchProjectDef`
  - `defName`：`DMSNF_SP_BaseTech`
  - `Abstract`：`true`
  - `tab`：`DMSNF_SpaceProjectTab`
  - 不默认要求 `HiTechResearchBench`
  - 各阶段节点自行覆盖 `techLevel`、`requiredResearchBuilding`、`requiredResearchFacilities`

---

## 4. 航天数据机制

### 4.1 数据形态

第一版建议采用全局资源：

- 新建 `GameComponent_DMSNF_AerospaceProgram`
- 保存：
  - `int totalData`
  - 已完成活动记录
- 在 DMSNF 研究页中显示当前航天数据。

### 4.2 活动定义

建议新增 Def 类型：

- `DMSNF.AerospaceActivityDef`

第一版活动草案：

| 活动 | 建议 defName | 产出数据 | 主要用途 |
|---|---|---|---|
| 发动机试车 | `DMSNF_Activity_EngineTest` | 50 | 第一阶段教学、改进型推进 |
| 探空火箭发射 | `DMSNF_Activity_SoundingLaunch` | 80 | 第二阶段卫星与入轨 |
| 轨道入轨测试 | `DMSNF_Activity_OrbitalInsertion` | 150 | 卫星与深空科学 |
| 重型火箭试射 | `DMSNF_Activity_HeavyLiftTest` | 250 | 超大型结构 |
| 核发动机试车 | `DMSNF_Activity_NuclearEngineTest` | 300 | 尖端核动力 |
| 高超音速试飞 | `DMSNF_Activity_HypersonicFlightTest` | 300 | 高超音速气动 |

### 4.3 研究门槛模型

- **改进型研发**：只要求定量航天数据，不限定来源活动。
- **全新构型研发**：指定活动 + 定量航天数据。

建议通过 `ModExtension` 实现：

```xml
<modExtensions>
  <li Class="DMSNF.ModExtension_AerospaceResearchRequirement">
    <dataCost>300</dataCost>
    <requiredActivities>
      <li>DMSNF_Activity_EngineTest</li>
    </requiredActivities>
  </li>
</modExtensions>
```

### 4.4 需要 Harmony 的位置

1. `ResearchProjectDef.CanStartNow` Postfix：检查数据与活动门槛。
2. `MainTabWindow_Research` 锁定原因：显示“需要航天数据 X / Y”“需要完成活动：发动机试车”。
3. `ResearchManager.SetCurrentProject` 或研究开始流程：开始研究时扣除数据。

---

## 5. 旧节点迁移

`DMSNF_Space_Launch_Technology` 已过时，计划删除。

当前引用位置：

- `1.6/Defs/Misc/ResearchProject.xml`：自身定义
- `DMSNF_Rockets.xml`：5 处
- `DMSNF_LauncherPad.xml`：2 处
- `DMSNF_Control_Terminal.xml`：1 处

大致重接方向：

| 现有内容 | 目标阶段/节点 |
|---|---|
| `DMSNF_LaunchpadS` | 第一阶段 / 基础箭体与分离 |
| `DMSNF_Building_CV1R` | 第一阶段 / 基础箭体与分离 |
| `DMSNF_Building_CV3R` | 第二阶段 / 中级推进系统 |
| `DMSNF_Building_CV10R` | 第二阶段 / 高级结构对接 |
| `DMSNF_LaunchpadL` | 第二阶段 / 高级结构对接 |
| `DMSNF_Control_Terminal` | 第二阶段 / 卫星与深空科学 |
| `DMSNF_Building_CV8R` / `CV12R` | 第三阶段 / 超大型与精密结构 |
| T1 民用载荷 | 第二阶段 / 卫星与深空科学 |
| T2 军用载荷 | 第三阶段对应节点 |

注意：删除研究 Def 可能对旧测试存档产生 Def 查找警告；若不考虑旧存档兼容，可以直接删除。

---

## 6. 待实现顺序

1. 新建 `DMSNF_SpaceProjectTab` 与 `DMSNF_SP_BaseTech`。
2. 写入第一阶段至第三阶段共 14 个 `ResearchProjectDef`。
3. 删除 `DMSNF_Space_Launch_Technology`，重接现有 8 处引用。
4. 实现 `DMSNF.AerospaceActivityDef`、`GameComponent_DMSNF_AerospaceProgram`。
5. 实现 `ModExtension_AerospaceResearchRequirement` 与 Harmony 判定。
6. 加入第一批活动：发动机试车、探空火箭发射。
7. 游戏内验证数据产出、研究门槛、UI 提示、旧内容可达性。
