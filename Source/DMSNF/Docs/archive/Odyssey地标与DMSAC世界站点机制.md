# Odyssey 地标（Landmark）与 DMSAC 世界站点（WorldSite）机制笔记

> **历史归档 / 外部参考**：本文是官方 Odyssey DLC 与外部模组 DMSAC 的研究记录，非当前实现依据。归档日期：2026-12-17。
> 参考源（RimWorld 官方源码 / DMSAC 模组）不在本仓库，内容可能随外部版本过期；当前实现 / 主文档见 [`../TODO_WorldAndNarrative.md`](../TODO_WorldAndNarrative.md)。

本文汇总对官方 Odyssey DLC 与参考模组 DMSAC（Ancient Corps）源码与 Def 的阅读结论，供 DMSNF 开发对照。文中路径为历史参考源的目录结构（`RimWorldOfficial` / `DMSAC`），不在本仓库中。

---

## 第一部分：RimWorld Odyssey — Landmark 生成机制

### 1.1 在世界生成中的顺序

Odyssey 在 `WorldGenerator.xml` 中插入一步 **Landmarks**，**order = 650**，位于 **Roads (600)** 之后、**Mutators (700)** 之前。

- 参考：`RimWorldOfficial/Odyssey/Defs/WorldGeneration/WorldGenerator.xml`
- Core：`RimWorldOfficial/Core/Defs/WorldGeneration/WorldGenerator.xml`（Mutators 注释为 After Landmarks）

### 1.2 核心算法：`WorldGenStep_Landmarks`（C#）

逻辑要点（类 `RimWorld.Planet.WorldGenStep_Landmarks`）：

1. **未启用 Odyssey** 则直接返回，不生成地标。
2. **目标数量**：  
   `目标数 = Round(该 PlanetLayer 地表格数 × 0.0022222223 × landmarkDensity 缩放)`  
   - 基础密度常数约 **0.00222…/格**。  
   - `landmarkDensity` 来自建世界界面（Sparse～Crowded），由 `LandmarkDensityUtility.GetScaleFactor()` 缩放（例如 Sparse≈0.05、Normal=1、Crowded=3）。
3. **为每种 `LandmarkDef` 收集候选格**：在**打乱**的 tile 索引上扫描，跳过已有 **MapParent** 占用的格，直到该类型凑满「目标数」个候选或扫完。
4. **剔除**没有任何候选的 `LandmarkDef`。
5. **循环放置**（带上限防死循环）：  
   - 按 **`commonality` 加权**随机选一个 `LandmarkDef`；  
   - 从该类型候选集中取一个 tile；  
   - 若该 tile 尚未使用，则 `Find.World.landmarks.AddLandmark(...)` 并记入已用集合。  
   **每个世界格最多一个地标。**

### 1.3 某种地标能否落在某一格：`LandmarkDef.IsValidTile`

与 XML 中 `mutatorChances` 的 **`Required="True"`** 强相关：

- 主生物群系不可通行或 **hilliness = Impassable** → 否。  
- **该格已有地标** → 否。  
- 格上存在 **`preventsLandmarks == true` 的 TileMutator** → 否。  
- **必须满足**：所有 **`Required`** mutator 均对该格 `IsValidTile`；或存在 **chance ≥ 1** 且 `IsValidTile` 的 mutator（配置检查也要求至少一项 chance≥1）。  
- **`coastRotateMode` 非 None** 时，需满足海岸邻格规则，且**邻居不能有地标**。  
- **不能落在有聚落的格**。

湖泊/海湾/峡谷等**地形形状**主要由对应 **`TileMutatorDef` + Worker 的 `IsValidTile`** 决定；`LandmarkDef` 负责把 mutator 组合成一种可放置的地标类型。

### 1.4 放置后：`WorldLandmarks.AddLandmark`

- 用 `landmarkDef.workerClass`（默认 `Landmark`）实例化。  
- **名称**：若有 `nameMaker`，用规则包生成；否则用 def 的 label。  
- **`mutatorChances`**：对每个条目 `Rand.Chance(chance)`，且 **Required 的 mutator 在非 `forced` 时也必须 `IsValidTile` 才会添加**；通过则 `AddMutator`。  
- **`comboLandmarkMutators`**：按 chance 尝试；成功则再添加组合 mutator，设 **`isComboLandmark = true`**，且**只采纳第一个成功的组合项**（实现中有 `break`）。

### 1.5 Odyssey 侧数据文件

| 内容 | 典型路径（参考源） |
|------|-------------------|
| 所有 `LandmarkDef` | `RimWorldOfficial/Odyssey/Defs/TileMutators/Landmarks.xml` |
| 地标命名规则包 | `RimWorldOfficial/Odyssey/Defs/RulePackDefs/RulePacks_Namers_Landmarks.xml` |
| TileMutator 定义 | `RimWorldOfficial/Odyssey/Defs/TileMutators/TileMutators_*.xml` |
| 地标密度 UI 文案 | `RimWorldOfficial/Odyssey/Languages/English/Keyed/Menus_Main.xml`（`PlanetLandmarkDensity*`） |
| 世界绘制层 | `RimWorldOfficial/Odyssey/Defs/PlanetLayerDefs/PlanetLayers.xml`（`WorldDrawLayer_Landmarks` 等） |

### 1.6 与任务/选址的关系（补充）

任务 XML 中的 `selectLandmarkChance`、`allowedLandmarks`、`canSelectComboLandmarks` 等走 **`TileFinder` / `FastTileFinder`**，用于**站点是否要求落在地标上**，与**世界生成批量撒地标**不是同一条管道，但共用同一套 `Landmark` 数据。

### 1.7 小结

Odyssey 地标由 **`WorldGenStep_Landmarks`** 在世界生成第 650 步执行：按**星球地标密度**算总个数，按各 `LandmarkDef` 的 **`commonality` 加权**抽签，在 **`IsValidTile` 通过的候选格**上放置，并通过 **`AddLandmark`** 投掷主/附加 **TileMutator**，可选 **组合地标 mutator**。模组侧通常通过增改 **`LandmarkDef` / `TileMutatorDef` / Worker 的 `IsValidTile`** 改变分布与表现。

---

## 第二部分：DMSAC — WorldSite 生成与实现

以下基于历史参考源 **`参考Source/DMSAC`**（不在本仓库；Def：`1.7/Defs/WorldSite/`，源码：`Source/AncientCorps/`）。

### 2.1 数据骨架

- **`WorldObjectDef`**（`WorldObjectDef.xml` 等）  
  - 多数站点 **`worldObjectClass` = `Site`**。  
  - 常见 Comp：`WorldObjectCompProperties_PatrolSquad`（DMSAC 自定义）、放弃、贸易、冷却、定时侦测突袭等。  
  - **例外**：`DMSAC_Garrison` 使用 **`worldObjectClass` = `AncientCorps.Company`**（`Site` 的子类），见 `SitePartDef_Company.xml`。

- **`SitePartDef`**  
  定义世界层图标、威胁、最小地图尺寸、`tags`、**`workerClass`**（如 **`SitePartWorker_Company`** 继承 **`SitePartWorker_Outpost`**）。

- **`GenStepDef`**（`linkWithSite` 指向对应 `SitePartDef`）  
  - **`genStep Class="Fortified.Structures.GenStep_FFFStructureGen"`**  
  - **`structureLayoutDefs`**：从多个布局中选取。  
  - 常用：`fullClear`、`preventBridgeable`、`filthTypes`、`symbolResolvers`（破损、垃圾、屋顶随机化等）。  

- **`StructureLayoutDef`**（类型 `Fortified.Structures.StructureLayoutDef`）  
  在 `StructureLayoutDef*.xml` 中用字符网格描述每格放置的 Thing。

**地图生成责任在依赖模组 Fortified.Structures（FFF）**；DMSAC 提供 Def 与部分 C# 行为。

### 2.2 开局世界生成：`SpawnAtWorldGen`

`DMSAC_LogisticTerminal`、`DMSAC_Graveyard` 在 `WorldObjectDef` 的 **`modExtensions`** 中配置 **`Fortified.Structures.SpawnAtWorldGen`**：

- `spawnPartOfFaction`：如 `DMS_AncientCorps`  
- `spawnCount`：如终端 7、墓地 3  
- `parts`：与站点部件对应的 def 名列表  
- `disallowedBiomes`：禁止生成的生物群系列表  

由 FFF 在**建世界时**放置这些 `Site`。

`DMSAC_FacilityEnterance`（地下设施入口）**无** `SpawnAtWorldGen`，主要依赖任务生成。

### 2.3 任务动态生成：`QuestScriptDef`

`QuestDef.xml` 中多条 **`QuestScriptDef`**（如 `DMSAC_OpportunitySite_Facility`、`DMSAC_OpportunitySite_Graveyard`）典型流程：

1. 点数与奖励相关子脚本（`Util_RandomizePointsChallengeRating` 等）  
2. **`QuestNode_GetSiteTile`**：得到 `siteTile`（可结合 `sitePartDefs`）  
3. **`Fortified.Structures.QuestNode_FFFGetFaction`**：锁定 `DMS_AncientCorps`  
4. **`QuestNode_GetSitePartDefsByTagsAndFaction` / `QuestNode_RandomNode`**：按 tag 随机站点部件  
5. **`QuestNode_GetDefaultSitePartsParams`** → **`Util_GenerateSite`** → **`QuestNode_SpawnWorldObjects`**

进入地图时仍由与 SitePart 绑定的 **`GenStep_FFFStructureGen`** 生成局部地图。

### 2.4 特殊：`Company`（连级营地 / Garrison）

**类 `AncientCorps.Company : Site`**（`Company.cs`）：

- **`PostMake`**：自动 **`AddPart(DMSAC_GarrisonSite)`**，威胁点来自 `StorytellerUtility.DefaultThreatPointsNow(Find.AnyPlayerHomeMap)`。  
- **`SpawnSetup`**：补派系、随机/匹配 **`CompanyDef`**、用 **`NameGenerator`** 起名。  
- **`PostMapGenerate`**：调用 **`Defcon_Rise`**，并 **`GenerateCompanyPawn()`**（在地图中心附近按 `CompanyDef.GeneratePawns()` 生成 pawn，组 **`LordJob_MechanoidsDefend`** 等）。

**`GameComponent_DefconLevel.DepolyNewCompany(Settlement target)`**：

- `WorldObjectMaker.MakeWorldObject(DMSAC_Garrison)`  
- `SetCompany`（按 DEFCON 等级筛选 `CompanyDef`）  
- `TileFinder.TryFindNewSiteTile` 找空位  
- `SetTarget(target)` 将营地置于目标聚落附近  
- `Find.WorldObjects.Add`  

这是**战役逻辑驱动的站点生成**，不依赖 `SpawnAtWorldGen`。

**`SitePartWorker_Company`**（`SitePartWorker_Company.cs`）：

- **`SitePartWorkerTick`**：站点无地图且不在突袭冷却内时执行 **`DoAction`**（对 **`combatRadius`** 内玩家基地按 MTB 触发 **`GameComponent_RaidCompany.RaidCompany`**），并对 **`Company`** 调用 **`DoAction()`**（目标聚落攻防、再部署、摧毁聚落等分支）。  
- **`PostMapGenerate`**：若古代军团对玩家敌对则 **`Defcon_Rise`**。  
- 威胁标签等通过 **`GetCompanyCount`**、**`Notify_GeneratedByQuestGen`** 与任务描述规则衔接。

### 2.5 `QuestNode_GetSiteTileOnRoad`

DMSAC 提供 **`QuestNode_GetSiteTileOnRoad`**（沿路找格、可按 SitePart 的 condition 世界范围钳制距离等），但当前 **`QuestDef.xml` 使用的是原版 `QuestNode_GetSiteTile`**，该节点为**可扩展备用**，未接入现有任务脚本。

### 2.6 责任划分简表

| 层级 | 主要责任方 |
|------|------------|
| 在世界地图上创建 `Site` / `Company` | FFF：`SpawnAtWorldGen`；任务：`Util_GenerateSite`；DMSAC：`GameComponent_DefconLevel` |
| SitePart 规则、威胁与 Tick | DMSAC：`SitePartDef` + `SitePartWorker_Company` 等 |
| 地图建筑与布局 | FFF：`GenStep_FFFStructureGen` + DMSAC：`StructureLayoutDef` |
| 巡逻与世界层行为 | DMSAC：`WorldObjectComp_PatrolSquad` 等 |

### 2.7 小结

DMSAC 式站点 = **`WorldObjectDef`（多为 `Site`）+ `SitePartDef` + `linkWithSite` 的 `GenStepDef` + `StructureLayoutDef`**，并依赖 **Fortified.Structures** 完成世界生成与地图 GenStep。连级营地路线额外依赖 **`Company` + `CompanyDef` + `SitePartWorker_Company` + `GameComponent_DefconLevel`**。

---

## 修订记录

| 日期 | 说明 |
|------|------|
| 2026-04-04 | 初稿：合并 Odyssey Landmark 与 DMSAC WorldSite 研究笔记 |
