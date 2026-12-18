# 03 · 生产方面与全派系能力模型

> 文档版本：v1.1｜最后更新：2026-11-17｜代码基线：`e61c590`（2026-12-18 迁移后；原设计基线 `df6efc7`）

> 上级索引：[ColonialOffice_UI_Framework.md](../ColonialOffice_UI_Framework.md)
> 范围：殖民发展页所使用的生产方面与能力判定
> 状态：开发规格（CPCB 映射后置）
> 实现契约：[10_Implementation_Contracts.md](./10_Implementation_Contracts.md)

## 1. 设计目标

- 用五个离散生产方面展示合作方全派系的产业能力；
- 不使用跨方面总体完整度；
- 不使用库存、财富或跨地图物流作为主要判定；
- 以“当地环境 + 相应工作台 / 生产设施”作为基本判定；
- 发展页只显示全派系能力状态，不显示具体基地名称；
- 能力判定与 CPCB 共用一套手动纳入的基地范围。

## 2. 五个生产方面

| 方面 | 定义 | 后续民用生产归属 |
|---|---|---|
| 原材料获取 | 矿物、燃料、植物、动物等初级资源获取能力 | 露天种植、水培、采掘、钻井 |
| 基本制造业 | 基础材料加工、食品加工、服装、艺术、简单制造 | 食品、服装、艺术暂归此方面；家具不纳入；具体子分类后置 |
| 医药制造 | 药品、医学制品、生物培养、相关化学产物 | 后续与 CPCB-PM 细化 |
| 精密制造业 | 精密部件、高级组件、合成材料、湿件和生物机械配套 | 后续与 CPCB-SE 细化 |
| 军火制造 | 武器、装甲、弹药、炮塔和军用装备 | 后续与 CPCB-WP 细化 |

## 3. 基地范围模型

### 3.1 数据单位

- 基地 = 一张由玩家手动纳入派系范围的地图；
- 一个派系可以包含多个基地；
- CPCB 与发展页共用同一套基地范围；
- 发展页不显示具体基地名称；
- 地图选择管理弹窗可以显示必要的地图名称和标识，供玩家勾选。

### 3.2 现有实现先例

当前 DMSNF 已有：

- `GameComponent_DMSNFColonialOfficeColonyScope`；
- `Dialog_DMSColonialOfficeColonyScope`；
- `CollectAuditScopeMaps`；
- CPCB 的 `BS` 条件使用评定范围进行环境判定。

新设计应将现有“主要地图 + 附加地图”的评定范围统一为“派系基地范围”，供 CPCB 和发展页共同使用。

### 3.3 纳入规则

- 玩家手动决定哪些地图属于基地范围；
- 只有纳入范围的地图参与能力判定；
- 地图被移出范围后立即不再影响状态；
- 地图被摧毁、移除或失去控制时，应从当前有效范围中剔除；
- 没有纳入任何基地时，发展页显示正式空状态；
- 不自动把所有玩家地图纳入范围。

## 4. 能力判定规则

### 4.1 总规则

对每个生产方面：

1. 遍历玩家手动纳入派系范围的地图；
2. 检查该地图是否满足方面的判定条件；
3. 任一地图满足，则该方面为“具备”；
4. 所有地图均不满足，则该方面为“未具备”；
5. 不统计通过基地数量；
6. 不展示具体通过基地名称；
7. 不把不同方面汇总为总完整度。

### 4.2 检测语义

#### 4.2.1 种植区

- 基地范围内任意地图存在 `RimWorld.Zone_Growing`；
- 该种植区至少有一个 cell；
- 不需要实际有作物；
- 不需要检查肥力、温度、屋顶、水培或电力；
- 只要存在玩家种植区，即视为原材料获取具备。

#### 4.2.2 建筑

- 只统计 `Building` 类型；
- 建筑必须 `Spawned`、未摧毁、属于玩家派系；
- `def.defName` 必须在方面检测集合中；
- 不统计蓝图、框架、未完工建筑；
- 不要求通电、未被禁用、有工人或正在执行 bill；
- 同一建筑可以同时计入多个方面。

#### 4.2.3 遍历范围

- 仅遍历玩家手动纳入派系范围的基地地图；
- 任一地图满足即视为全派系具备；
- 不自动回退到当前地图；
- 基地范围为空时，全部方面为未具备，原因是“尚未纳入派系基地范围”。

### 4.3 原材料获取

满足以下任一条件即可：

- 地图上存在任意 `Zone_Growing`，且至少一个 cell；
- 地图上存在以下任一建筑：
  - `HydroponicsBasin`；
  - `DeepDrill`；
  - `DMSNF_Improved_Deep_Drill`；
  - `DMSNF_DeepDrill_Auto`；
  - `DMSNF_Fueldrillingwell`。

### 4.4 基本制造业

满足以下任一建筑检测对象即可：

- Core：
  - `CraftingSpot`；
  - `ElectricSmithy`；
  - `FueledSmithy`；
  - `TableMachining`；
  - `ElectricSmelter`；
  - `TableStonecutter`；
  - `BiofuelRefinery`；
  - `ElectricStove`；
  - `FueledStove`；
  - `ButcherSpot`；
  - `TableButcher`；
  - `HandTailoringBench`；
  - `ElectricTailoringBench`；
  - `TableSculpting`；
  - `Brewery`；
  - `FermentingBarrel`。
- DMS / DMSNF：
  - `DMS_AutoMill`；
  - `DMS_LabFurnace`；
  - `DMS_Furnace`；
  - `DMS_LabReactor`；
  - `DMS_ReactionChamber`；
  - `DMSNF_Continuous_Sintering_Furnace`；
  - `DMSNF_ManualPress`；
  - `DMSNF_ICS`。

家具不纳入本方面。食品、服装、艺术当前归入本方面，但不在 UI 中显示子分类。

### 4.5 医药制造

满足以下任一建筑检测对象即可：

- `DrugLab`；
- `DMSNF_Cleanbench`；
- `DMSNF_Biochemical_Reactor`；
- `DMS_TableArtifuscle`；
- `DMS_ReactionChamber`。

### 4.6 精密制造业

满足以下任一建筑检测对象即可：

- `FabricationBench`；
- `TableMachining`；
- `DMS_TableMachinePrinter`；
- `DMS_TableStampManual`；
- `DMS_TableArtifuscle`；
- `DMS_ReactionChamber`；
- `DMSNF_ManualPress`。

### 4.7 军火制造

满足以下任一建筑检测对象即可：

- `ElectricSmithy`；
- `FueledSmithy`；
- `TableMachining`；
- `FabricationBench`；
- `DMS_TableMachinePrinter`。

### 4.8 多方面重叠

同一工作台可以同时计入多个方面，例如：

- `TableMachining` 可同时计入基本制造业、精密制造业、军火制造；
- `FabricationBench` 可同时计入精密制造业、军火制造；
- `DMS_TableMachinePrinter` 可同时计入基本制造业、精密制造业、军火制造；
- `DMS_TableArtifuscle` 可同时计入医药制造、精密制造业；
- `DMS_ReactionChamber` 可同时计入基本制造业、医药制造、精密制造业。

不要求为每个工作台指定唯一方面。

## 5. 状态模型

### 5.1 方面状态

每个方面只有两种主状态：

- `具备`；
- `未具备`。

可附带简短原因：

- 未纳入基地；
- 缺少相应工作台；
- 缺少原料生产设施；
- 缺少种植区。

不显示：

- 百分比；
- 总完整度；
- 基地通过数量；
- 具体基地名称；
- 各基地逐项明细；
- 面向开发者的原始 Def 列表。

### 5.2 原因显示原则

- 原因只用于解释“为什么未具备”；
- 不显示大段条件清单；
- 不显示与关系无关的数值；
- 不显示关系标签。

## 6. 刷新规则

需要重新计算方面状态的情况：

- 玩家修改基地范围；
- 地图新增或移除；
- 地图归属变化；
- 工作台建造或拆除；
- 种植区新建或删除；
- 页面再次进入；
- 手动刷新（如设计有）。

不在每帧扫描全地图。

## 7. 与 CPCB 的关系

- CPCB 是某方面能力的证明；
- 生产方面是路线引导与全派系能力汇总；
- 二者共用基地范围；
- 发展页可以引用 CPCB 状态，但不重复实现 CPCB 条件；
- CPCB 的详细重构与最终映射另行处理；
- 不允许 CPCB 和发展页对同一生产方面给出互相矛盾的状态。

## 8. 与 SpaceProject 的关系

- SpaceProject 的研究、活动与解锁内容按生产方面归类；
- 发展页默认只展示方面摘要；
- 详细研究、活动、试验记录和结果通过深入查看；
- 不把 SpaceProject 全图直接铺开；
- 不展示未实装内容；
- 不创建总体航天完成度。

## 9. 边界状态

- 无基地：显示“尚未纳入派系基地范围”；
- 无实装方面：显示正式空状态；
- 仅有种植区：原材料获取为具备；
- 仅有水培：原材料获取为具备；
- 仅有钻井/采掘：原材料获取为具备；
- 家具存在：不影响基本制造业状态；
- 关系敌对：办公室封锁，发展页不显示。

## 10. 验收标准

- [ ] 五个方面均可独立显示“具备 / 未具备”；
- [ ] 家具不参与判定；
- [ ] 存在种植区即判定原材料获取具备；
- [ ] 水培或采掘设施也可判定原材料获取具备；
- [ ] 除原材料外，其他方面不额外检查生物群系；
- [ ] 任一纳入基地满足条件即视为全派系具备；
- [ ] 不出现总体完整度、百分比或方面总和；
- [ ] 不显示具体基地名称；
- [ ] 同一工作台可以计入多个方面；
- [ ] CPCB 与发展页共用同一套基地范围；
- [ ] 基地范围为空时状态为未具备并显示空状态说明；
- [ ] 不显示关系标签和当前好感度。
