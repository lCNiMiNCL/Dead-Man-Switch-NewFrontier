# 10 · 实现契约

> 文档版本：v1.1｜最后更新：2026-11-17｜代码基线：`e61c590`（2026-12-18 迁移后；原设计基线 `df6efc7`）

> 上级索引：[ColonialOffice_UI_Framework.md](../ColonialOffice_UI_Framework.md)
> 状态：开发规格
> 迁移后基线：`origin/main` @ `e61c590`，文档版本 v1.1（原设计基线 `df6efc7`）
> 说明：本文件把设计决策落成可实现的页面 ID、状态、数据来源与判定规则；不包含代码实现。

---

## 1. 目标导航契约

### 1.1 顶层页面

最终采用三个顶层页面：

| 顶层页面 | 页面 ID | 说明 |
|---|---|---|
| 主页 | `Home` | 官方接待、权益概览、公告、FAQ、值班官、跑马灯 |
| 产业概况 | `Development` | 五类生产方面与全派系能力状态 |
| 合作事务 | `Affairs` | 五个业务页的容器 |

「合作事务」内部固定五个子页：

| 子页 | 子页 ID | URL |
|---|---|---|
| 资格许可 | `Qualification` | `cf://colony-office/affairs/qualification/` |
| 物资配给 | `Materiel` | `cf://colony-office/affairs/materiel/` |
| 任务承接 | `Tasks` | `cf://colony-office/affairs/tasks/` |
| 特许采办 | `Procurement` | `cf://colony-office/affairs/procurement/` |
| 支援服务 | `Support` | `cf://colony-office/affairs/support/` |

首页和产业概况路径：

- `cf://colony-office/home/`
- `cf://colony-office/development/`

### 1.2 主导航标签

固定使用：

- `主页`
- `产业概况`
- `合作事务`

合作事务页内部使用二级导航：

- `资格许可`
- `物资配给`
- `任务承接`
- `特许采办`
- `支援服务`

不允许再将五个业务页作为一级主导航中的平级页面。

### 1.3 导航状态字段

引入以下导航状态：

```text
ColonialOfficeNavigationState
├── PrimarySection: Home | Development | Affairs
├── AffairsPage: Qualification | Materiel | Tasks | Procurement | Support
├── DevelopmentAspect: RawMaterials | BasicManufacturing | Pharma | Precision | Arms | null
├── HomeSubview: Landing | Faq | DutyOfficer
└── HistoryStack: List<NavigationFrame>
```

默认值：

- 打开办公室：`PrimarySection = Home`，`HomeSubview = Landing`；
- 进入合作事务：`AffairsPage = Qualification`；
- 进入产业概况：`DevelopmentAspect = null`，显示方面列表；
- 关闭窗口：清空历史栈并重置到 Home/Landing。

`HomeSubview.Faq` 表示 FAQ 覆盖层的打开状态，不表示独立业务页面。FAQ 仍以覆盖层呈现；关闭覆盖层后恢复打开者，历史帧只负责恢复该状态。

### 1.4 历史帧

每个历史帧至少保存：

- `PrimarySection`；
- `AffairsPage`；
- `DevelopmentAspect`；
- `HomeSubview`。

返回规则：

- 从发展页进入业务页后，返回应恢复发展页当前展开方面；
- 从主页进入发展页后，返回主页当前 landing/FAQ/值班官子状态；
- 关闭窗口后不保留历史栈。

---

## 2. 基地范围契约

### 2.1 共享范围

CPCB 与产业概况页共用同一套基地范围：

- `PrimaryAuditMapUniqueId`；
- `AnnexMapUniqueIds`；
- 实际有效范围 = 存在的主基地 + 存在的已勾选附加地图。

保留现有 `GameComponent_DMSNFColonialOfficeColonyScope` 的持久化字段，但用户可见语义统一为“派系基地范围”。

### 2.2 不做自动当前地图回退

现有 `CollectAuditScopeMaps` 在范围为空时会回退到 `Find.CurrentMap`。

新的发展页和共享范围契约要求：

- **不自动把当前地图当作已纳入基地**；
- 范围为空时，所有生产方面显示“未具备”，原因是“尚未纳入派系基地范围”；
- CPCB 页面也需要对空范围显示空状态，而不是静默使用当前地图。

实现时可采用新的 `CollectFactionBaseMaps` 或在共享工具中提供 `allowCurrentMapFallback: false` 的路径；具体实现由开发决定，但行为必须符合本契约。

### 2.3 地图候选

候选地图沿用当前办公室的“玩家存在”概念：

- 玩家控制的主要地图；
- 有自由殖民者或玩家建筑的玩家地图；
- 已包含在范围中的地图始终可见；
- 口袋地图允许显示标识并允许玩家决定是否纳入；
- 任务地图和临时地图不自动纳入，但如当前候选逻辑允许玩家勾选，则遵循同一手动规则。

### 2.4 地图变化

- 地图销毁或失去控制：从有效范围移除；
- 地图重新出现或重新被控制：不自动重新纳入，除非玩家再次勾选；
- 范围变化后刷新 CPCB 和发展页状态；
- 具体失效缓存可使用地图 uniqueID 排序后的指纹。

---

## 3. 生产方面契约

### 3.1 方面枚举

```text
ProductionAspectId
├── RawMaterials
├── BasicManufacturing
├── Pharmaceutical
├── PrecisionManufacturing
└── ArmsManufacturing
```

固定显示顺序：

1. 原材料获取
2. 基本制造业
3. 医药制造
4. 精密制造业
5. 军火制造

### 3.2 状态模型

```text
ProductionAspectStatus
├── Available
├── MissingBaseScope
├── MissingDetector
└── NoImplementedContent
```

UI 映射：

- `Available` → “具备”
- `MissingBaseScope` → “未具备”，原因“尚未纳入派系基地范围”
- `MissingDetector` → “未具备”，原因“缺少相应生产设施”
- `NoImplementedContent` → 不展示该方面，或按内容盘点决定隐藏

不输出：

- 百分比；
- 总完整度；
- 基地数量；
- 基地名称；
- 方面总分。

### 3.3 检测器类型

```text
AspectDetector
├── GrowingZone
└── BuildingDefSet
```

### 3.4 种植区检测

`RawMaterials` 的 `GrowingZone` 检测语义：

- 遍历基地范围内每张地图；
- 检查 `map.zoneManager.AllZones` 是否存在 `RimWorld.Zone_Growing`；
- 至少一个 `Zone_Growing` 的 `Cells.Count > 0` 即视为原材料获取具备；
- 不检查作物、肥力、温度、屋顶、水培、电力或实际收获；
- 玩家划定的种植区即满足；
- 不要求同时存在水培设施或工作台。

### 3.5 建筑检测

`BuildingDefSet` 检测语义：

- 遍历基地范围内每张地图；
- 只统计 `Building` 类型；
- `Spawned == true`；
- `Destroyed == false`；
- `Faction == Faction.OfPlayer`；
- `def.defName` 在方面检测集合中；
- 不统计蓝图、框架、未完工建筑；
- 不要求通电、未被禁用、有工人或正在执行 bill；
- 不要求工作台房间类型正确；
- 同一建筑可以被多个方面同时匹配。

如果使用 `map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial)` 可能漏掉某些自定义建筑，则应以“玩家拥有的 spawned Building 集合”作为统一遍历来源，并按 defName 过滤。

### 3.6 检测集合（v1 最终范围）

#### RawMaterials

种植区特殊规则：

- `Zone_Growing`。

建筑：

- `HydroponicsBasin`
- `DeepDrill`
- `DMSNF_Improved_Deep_Drill`
- `DMSNF_DeepDrill_Auto`
- `DMSNF_Fueldrillingwell`

#### BasicManufacturing

- `CraftingSpot`
- `ElectricSmithy`
- `FueledSmithy`
- `TableMachining`
- `ElectricSmelter`
- `TableStonecutter`
- `BiofuelRefinery`
- `ElectricStove`
- `FueledStove`
- `ButcherSpot`
- `TableButcher`
- `HandTailoringBench`
- `ElectricTailoringBench`
- `TableSculpting`
- `Brewery`
- `FermentingBarrel`
- `DMS_AutoMill`
- `DMS_LabFurnace`
- `DMS_Furnace`
- `DMS_LabReactor`
- `DMS_ReactionChamber`
- `DMSNF_Continuous_Sintering_Furnace`
- `DMSNF_ManualPress`
- `DMSNF_ICS`

家具不纳入本方面。

#### Pharmaceutical

- `DrugLab`
- `DMSNF_Cleanbench`
- `DMSNF_Biochemical_Reactor`
- `DMS_TableArtifuscle`
- `DMS_ReactionChamber`

#### PrecisionManufacturing

- `FabricationBench`
- `TableMachining`
- `DMS_TableMachinePrinter`
- `DMS_TableStampManual`
- `DMS_TableArtifuscle`
- `DMS_ReactionChamber`
- `DMSNF_ManualPress`

#### ArmsManufacturing

- `ElectricSmithy`
- `FueledSmithy`
- `TableMachining`
- `FabricationBench`
- `DMS_TableMachinePrinter`

### 3.7 食物、服装、艺术和家具

- 家具：**明确不纳入**，检测集合中不得出现家具类工作台或家具建筑。
- 食品、服装、艺术：当前归入 `BasicManufacturing`，但发展页不显示其子分类。
- 后续 CPCB 资质细化时再决定是否拆出子方面、单独资格或改变归属。
- 该后置不影响 `BasicManufacturing` 检测集合的当前实现。

### 3.8 刷新

需要重算方面状态：

- 基地范围变化；
- 地图新增/移除/归属变化；
- 工作台建造/拆除；
- 种植区创建/删除；
- 再次进入发展页；
- 手动刷新（如实现）。

内部可使用范围指纹 + 地图重建索引 + 建造/拆除事件或页面进入时重算。

---

## 4. 关系与服务契约

### 4.1 关系来源

- 使用 `ContactFaction.PlayerRelationKind` / `FactionRelationKind`；
- 不创造新关系值；
- 不允许 UI 用文字标签直接展示关系；
- 关系阈值参考原版：`75` 盟友、`-75` 敌对、回到 `0` 退出极端状态。

### 4.2 服务 ID

```text
SupportServiceId
├── MilitaryAid
├── FireSupport
├── TradeCaravan
└── WorkerTeam
```

VEF 外部雇佣 / 合同不属于 `SupportServiceId`，独立为：

```text
ExternalServiceId.VefHireOrContract
```

### 4.3 服务可用状态

```text
SupportServiceState
├── Available
├── LockedByRelationship
├── LockedByConditions
├── Suspended
├── UnavailableDlc
└── UnavailableVef
```

映射：

- `LockedByRelationship`：中立时用于 DMSNF 支援服务；显示成本，按钮不可用；不得显示“盟友/未结盟”标签。
- `LockedByConditions`：配额、冷却、许可、温度、目标等不满足。
- `Suspended`：采办违约等全局服务暂停。
- `UnavailableDlc`：Royalty 或其他依赖未启用。
- `UnavailableVef`：VEF 不可用，仅用于外部区域。

### 4.4 服务门槛与成本

| 服务 ID | 关系要求 | 成本字段 | 当前参考值 | 其他条件 |
|---|---|---|---|---|
| `MilitaryAid` | 盟友 | `goodwillCost` | `25` | 冷却、温度、组合许可、在场敌对单位 |
| `FireSupport` | 盟友 | `quotaCost` | 按弹种/类型计算 | 配额、冷却、许可、目标 |
| `TradeCaravan` | 盟友 | `goodwillCost` | `15` | 温度、冷却、商队类型、许可 |
| `WorkerTeam` | 盟友 | `quotaCost` | `1024` | Royalty 许可、配额、冷却 |
| `ExternalHire` | VEF 自身规则 | `silverCost`/期限/风险 | VEF 计算 | 办公室敌对时整体封锁 |

当前配额常量：`WorkerTeamQuota = 1024`、`MortarQuota = 256`、`ArtilleryQuota = 512`。火力求援的实际配额可能由现有 `QuotaCost` 结合弹种计算，UI 不得硬编码单一数值。

### 4.5 中立支援页

- 支援页可打开；
- 上述 DMSNF 服务均显示为 `LockedByRelationship`；
- 显示服务名称、说明、成本与当前不可用状态；
- 不显示关系标签；
- 不扣资源；
- VEF 外部区域按 VEF 规则处理。

---

## 5. Home / Development 状态契约

### 5.1 Home

```text
HomeState
├── RelationTone: HostileBlocked | Neutral | Ally
├── WelcomeKey: 由 RelationTone 选择
├── BenefitsOverviewVisible: true
├── AnnouncementIndex: 当前公告
├── HomeSubview: Landing | Faq | DutyOfficer
└── RefreshReason: Open | PageEnter | RelationChanged
```

- 敌对不进入正常 Home，显示封锁页；
- `RelationTone` 只决定文案选择，不显示文字标签；
- 主页不持有当前目标、好感度数值、发展方面状态；
- `HomeSubview.Faq` 是覆盖层状态，不是独立页面；
- 主页视觉执行 `04_Home_Page.md` 的单阅读路径与首屏主入口规则。

### 5.2 Development

```text
DevelopmentState
├── ScopeFingerprint
├── ScopeEmpty: bool
├── Aspects: ProductionAspectStatus[5]
├── SelectedAspect: ProductionAspectId?
└── RefreshReason: Open | ScopeChanged | MapChanged | Manual
```

- 五方面固定顺序；
- 只显示全派系状态；
- 不显示具体基地名称；
- 无基地范围时全部 `MissingBaseScope`，并显示空状态；
- 不显示当前共同目标。

---

## 6. 页面跳转契约

| 来源 | 目标 | 必需携带状态 |
|---|---|---|
| 主页 | 产业概况 | `HomeSubview` 留作返回 |
| 主页 | 合作事务 | `AffairsPage` 默认 `Qualification` |
| 产业概况 | 资格许可 | `SelectedAspect` 留作返回 |
| 产业概况 | 支援页/物资页 | `SelectedAspect` 留作返回 |
| 合作事务 | 主页 | 保留当前 `AffairsPage` 供后退 |
| 合作事务 | 产业概况 | 不带 `SelectedAspect` |

关闭窗口清空全部状态。

---

## 7. 需求 ID 索引

后续 TODO 应引用以下需求 ID：

- `COUI-NAV-01`：三顶层导航与 Affairs 子页；
- `COUI-NAV-02`：URL/历史栈；
- `COUI-SCOPE-01`：共享基地范围；
- `COUI-PROD-01`：五类方面状态；
- `COUI-PROD-02`：种植区检测；
- `COUI-PROD-03`：工作台检测；
- `COUI-REL-01`：三档关系与禁用状态；
- `COUI-COST-01`：好感度成本显示；
- `COUI-HOME-01`：主页区域与文案；
- `COUI-DEV-01`：发展页布局与状态；
- `COUI-BIZ-01`：业务页保留行为；
- `COUI-SUPPORT-01`：DMSNF 支援门槛；
- `COUI-VEF-01`：VEF 外部区域；
- `COUI-COPY-01`：文案 Key 与英文回退；
- `COUI-TEST-01`：验收矩阵。

---

## 8. 定义完成条件

本契约只有在以下事项完成后，才可由 TODO 表排期并进入实现：

- 顶层导航和 `Affairs` 子页结构已确认；
- 基地范围无隐式当前地图回退；
- 五类方面的检测集合和状态模型可执行；
- 支援服务的状态、成本和禁用文案可执行；
- Home/Development 状态字段确定；
- 文案 Key 和英文回退策略确定；
- 验收场景包含测试数据和预期结果。


---

## 9. 现有代码锚点

实现时应优先复用以下现有代码，不要另起一套系统：

| 领域 | 现有锚点 | 用途 |
|---|---|---|
| 壳层/导航 | `Dialog_DMSColonialOffice` | URL、历史栈、主导航、页面切换 |
| 主页 | `Page_Home` | Landing / FAQ / DutyOfficer 子视图 |
| 资格 | `Page_QualificationNotice`、`CpcbQualificationEvaluator` | CPCB 状态与能力证明 |
| 物资 | `Page_MaterialAllocation`、`GameComponent_DMSNFColonialOfficeMateriel` | 配额、目录、空投 |
| 任务 | `Page_TaskUndertaking`、委托板 | 委托与任务发布 |
| 采办 | `Page_ProcurementContract`、`ProcurementSettlement` | 特许采办闭环 |
| 支援 | `Page_Cooperation` | 支援渠道与服务卡 |
| 关系 | `ColonialOfficeRelationUtility`、`FactionRelationKind` | 关系状态与门户封锁 |
| 军事增援 | `ColonialOfficeMilitaryAidUtility` | 军事增援条件与执行 |
| 商队 | `ColonialOfficeCaravanRequestUtility` | 商队条件与执行 |
| 火力/工人队 | `ColonialOfficeSupportPermitBridge` | 配额制支援与许可 |
| VEF | `VefColonialOfficeBridge` | 外部雇佣/合同 |
| 基地范围 | `GameComponent_DMSNFColonialOfficeColonyScope`、`Dialog_DMSColonialOfficeColonyScope`、`ColonialOfficeColonyScopeUtility` | 手动范围、主基地/附加地图、候选地图 |
| 跑马灯/新闻 | `ColonialOfficeMarqueeText`、`NewsEntryDef` | 官网新闻与主页公告来源 |

现有行为细节以 `ColonialOffice.md` 和当前迁移后基线 `e61c590` 为准（原设计基线 `df6efc7`）。

## 10. Royalty 缺失行为

- `MilitaryAid` 使用 DMS 支援组合，不因 Royalty 缺失而自动隐藏；仍按盟友和其他条件判断。
- `FireSupport` 和 `WorkerTeam` 依赖 Royalty 许可：Royalty 未启用时隐藏或显示正式不可用，不显示红字。
- 特许采办中的军事支援点数发放：Royalty 未启用时跳过军事分成，保留白银/配额结算，并显示 `Payout_MilitarySkipped` 说明。
- 任何依赖 Royalty 的内容必须在 UI 层有 `UnavailableDlc` 状态，不显示可点击按钮。
- VEF 外部雇佣与 Royalty 无关，按 VEF 自身可用性判断。

## 11. 主页公告来源

- 主页公告区复用现有 `NewsEntryDef` / `ColonialOfficeMarqueeText` 新闻池；
- 不新建第二套新闻系统；
- 选择规则：当前 `ContactFaction.PlayerRelationKind` 对应的新闻分类，取第一条可用条目；
- 没有可用条目时使用 `DMSNF_ColonialOffice_Home_Notice_Fallback`；
- 公告不显示关系数值、关系标签或具体成本；
- 主页公告与底栏跑马灯可以使用同一新闻池，但不得重复显示同一条内容作为两个独立公告。

## 12. CPCB 与 SpaceProject 桥接契约

### 12.1 CPCB

```text
CpcbProofState
├── NotMapped
├── NotQualified
└── Qualified
```

- `NotMapped`：该方面暂无对应 CPCB 资格，不阻塞生产方面状态；
- `NotQualified`：有对应资格但未取得；
- `Qualified`：已取得；
- 发展页只显示 CPCB 能力证明，不重复判定资格；
- CPCB 详细映射在 CPCB 重构时补充，`NotMapped` 可先用于未映射方面。

### 12.2 SpaceProject

```text
SpaceProjectRouteState
├── NotMapped
├── MappedSummary
└── MappedDetail
```

- `NotMapped`：发展页不显示 SpaceProject 区域；
- `MappedSummary`：显示研究/活动/解锁摘要；
- `MappedDetail`：按需展开详细内容；
- 只显示已实装内容；
- 不显示未实装计划；
- 不建立总航天完成度。

## 13. 文档与实现完成判据

一个页面/功能可交给开发前，至少满足：

- 有对应需求 ID；
- 有明确的数据来源和现有代码锚点；
- 有明确的状态枚举与默认值；
- 有明确的空状态、禁用态和失败反馈；
- 有对应的中文 Key；
- 有 `08` 中的验收场景和预期结果；
- 未定事项已记录到 `09`，且有阻塞级别。

不满足以上条件的条目不得以“看起来差不多”为由进入实现。
