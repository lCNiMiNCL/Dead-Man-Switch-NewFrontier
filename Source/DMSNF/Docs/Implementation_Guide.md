# DMSNF Retrofit 改造系统与自动化实现指南

> 最后核对：2026-12-17

本文档总结了 DMSNF 改造系统（Retrofit System）及其自动化分支（DMSNF_Retrofit_Automation）的底层实现细节与当前状态。经过深度性能优化，核心逻辑具备极低 CPU 占用、**Tick / 设施链接等热路径尽量避免分配**，以及高度可配的特点（UI、工作扫描等仍会有常规模组分配）。

## 实现方案与状态概要

| 功能 | 状态 | 说明 |
|------|------|------|
| 基础改造（安装/卸载、效率与电力） | 已实现 | 支持“等待安装/等待卸载”状态，含安装与卸载 WorkGiver/JobDriver 流程 |
| 自动化工作台白名单与 Tick 短路 | 已实现 | AutomatableBenches 缓存 + Tick Prefix 未改装时直接 return false |
| 机械柜仅对已改装工作台可链接 | 已实现 | CanLinkTo / IsValidFacilityForMe 的 Harmony Prefix，按 AutomatableBenches 判定 |
| 改装后/拆除后机械柜自动链接/解除 | 已实现 | `AutomatableBenches` 成员变化时由 `UpdateAutomationCache` 调用 `Notify_ThingChanged`；其余改造变更由 `RecacheStats` 兜底通知，避免重复 Relink |
| 变压器（FT_transformer）仅对安装 VFD 的工作台可链接 | 已实现 | CanLinkTo / IsValidFacilityForMe 的 Harmony Prefix，按 HasRetrofit(VFD) 判定；非自动化改造时由 RecacheStats 兜底 Notify（与自动化路径去重） |
| 自动化产物品质（按配方技能） | 已实现 | WorkGiver_DoAutonomousBill 的 JobOnThing/HasJobOnThing Postfix 限制完成者 |
| 链接线在放置蓝图时显示 | 设计如此 | 放置蓝图时由原版绘制引导线，便于玩家知晓该建筑可链接机械柜；不对链接线做额外 Patch |
| 改造研究前提（`requiredResearch`） | 已实现 | 未完成研究时（God Mode 除外）该条不进入可应用列表；详见 1.3 |
| 改造 UI 贴图与主 Gizmo 可配置 | 已实现 | 浮动菜单图标由 `RetrofitDef.uiIconPath` 与 `GetMenuUiIcon()` 控制；主「改装组件管理」按钮由 `UI/DMSNF_RetrofitGizmo` 与可选 `mainGizmoIconPath` 控制（见 1.5） |
| 改造派工扫描（Map 组件） | 已实现 | `Retrofittables` / `PendingInstall` / `PendingUninstall` 为运行时 `HashSet`；WorkGiver 只枚举对应 Pending 集合，零件寻路在 `HasJobOnThing`/`JobOnThing`。注入与重建见 `MapInject_MapComponent_DMSNF.cs` |

---

## 1. 基础改造系统 (DMSNF_Retrofit)

### 1.1 核心组件与缓存机制
工作台等建筑通过附加 `CompRetrofittable` 组件来支持改造。核心理念为**事件驱动的局部缓存（Event-Driven Caching）**：
- **局部缓存**：在建筑加载（`PostSpawnSetup`）、安装或拆除改造件时，触发 `RecacheStats()`。
- **初始化/读档补发信号**：`CompRetrofittable.PostSpawnSetup` 在 `RecacheStats()` 后会补发一次 `BroadcastCompSignal("retrofitted")`，使依赖该信号更新本地缓存的组件（如 `CompFuelAndPowerSpawner`、`CompAutoMiner`、`CompPowerBuffer`）在首次生成与读档后也能对齐最新改造缓存。
- **与 comp 声明顺序解耦**：即使 Def 中 `CompFuelAndPowerSpawner` 的 `PostSpawnSetup` 先于 `CompRetrofittable` 执行，后续补发的 `retrofitted` 仍会触发二次重算，避免缓存长期停留在初始 1 倍。
- **数据汇总**：该方法遍历已安装的改造，计算汇总总效率偏移（`workSpeedFactor`）、耗电偏移（`powerConsumptionOffset`）、耗电比例（`Factor`）等，并将其缓存在私有浮点字段中。
- **静态查询**：其他原版或外部管线需要读取改造属性时，只需访问 Getter 方法，直接返回浮点值缓存，无需重复遍历字典或 List。
- **自动化缓存与设施通知**：`RecacheStats` 内调用 `UpdateAutomationCache` 同步 `AutomatableBenches`；安装/拆除时若自动化路径未通知，则由 `RecacheStats` 兜底一次 `Notify_ThingChanged`。首次生成/读档仅在确有已安装改装时才兜底，避免无改装建筑触发多余的 RelinkAll。
- **待办集合同步**：`RecacheStats` 不负责待办集合；`PostSpawnSetup`、`InstallRetrofit`、`RemoveRetrofit`、`SetRetrofitState`、`PostDeSpawn` 通过 `MapComponent_DMSNF.SyncPendingWork` / `RemoveFromPendingWork` 维护 `PendingInstall` / `PendingUninstall`。

### 1.2 效率与电力计算
- **工作效率**：改造通过重写原版的 `GetStatFactor(StatDef stat)` 来起效。当外部系统请求 `StatDefOf.WorkTableWorkSpeedFactor` 时，返回 `1f + GetWorkSpeedFactor()` 进行乘算，与原版 StatWorker 无缝对接。
- **耗电量计算（基础缩放法）**：为了兼容各种具有不同基础耗电量的工作台，采用了**百分比乘数（Factor）缩放**。
  - `RetrofitDef` 提供了 `powerConsumptionFactorWork` 和 `powerConsumptionFactorIdle` 两个乘数变量（例如 0.8 表示基础增加 80%，-0.8 表示基础减少 80%）。
  - 在修改电力的 Harmony 补丁中，最终耗电计算公式为：`基础耗电量 + (基础耗电量 * 乘数) + 绝对耗电量偏移`。这确保了工作台可以精准地根据其原版耗电按比例降耗或增耗，并防止负功耗变成发电机。

### 1.3 研究前提与 UI（`requiredResearch`）

- **`RetrofitDef.requiredResearch`（可选）**：可指向任意 `ResearchProjectDef`。在 XML 中填写该字段后，表示**完成对应研究**是启用该改造方案的前提之一。
- **判定链**：`CompRetrofittable` 通过 `GetApplicableRetrofits()` 收集改造时，会调用 `RetrofitDef.CanApplyTo(建筑)`。若配置了 `requiredResearch` 且 `!requiredResearch.IsFinished`，则 **非 God Mode** 下 `CanApplyTo` 返回 **false**，该条改造**不会**进入可应用列表。
- **玩家可见效果**：在未完成对应研究且非 God Mode 时，该工作台**不会出现**该改造的浮动菜单项，因此**无法**进入「等待安装 / 指派安装工作」等改造流程；完成研究后，界面与流程恢复正常。
- **与配方的关系**：制作改造零件的 `RecipeDef.researchPrerequisites` 若与 `requiredResearch` 对齐，可避免「能做零件却不能装」或反之的割裂感；二者独立配置，需在数据上自行保持一致。
- **God Mode**：开启 God Mode 时，`CanApplyTo` **放宽** `requiredResearch` 判定，未完成研究的改造也会进入 `GetApplicableRetrofits()` 并出现在菜单中；点击后的直接安装/卸载仍由 `HandleRetrofitAction` 中的 God Mode 分支处理。

### 1.4 卸载改装件（工作台执行）实现

- **状态机扩展**：`RetrofitState` 新增 `Uninstall`。`CompRetrofittable` 新增 `NeedsUninstall` 与 `RetrofitsToUninstall()`，用于工作分配扫描。
- **交互流程**：在改造菜单中，已安装改造点击后进入“卸载中（点击取消）”；再次点击可取消并回到已安装状态。未安装改造仍沿用“安装中（点击取消）”流程。
- **卸载工作分配**：新增 `WorkGiver_RetrofitUninstallBuilding`，扫描 `MapComponent_DMSNF.PendingUninstall`，仅对存在 `Uninstall` 状态的建筑发放工作。安装侧对应扫描 `PendingInstall`。
- **地图组件**：每张地图在 `FinalizeInit` 时注入 `MapComponent_DMSNF`（与发射台 `MapInject_LaunchBlastFXPatch` 同模式）；若组件是后来注入的，注入后会调用 `RebuildRuntimeCaches()` 按当前 Thing 列表重建 `Retrofittables` 与两个 Pending 集合。`CompRetrofittable` 在 `PostSpawnSetup` / `PostDeSpawn` 中维护这些运行时集合（`HashSet`，不存档）。
- **安装工预留**：`JobDriver_RetrofitBuilding.TryMakePreToilReservations` 同时对建筑（targetA）与零件（targetB）`Reserve`，与 Toil 内预留一致。
- **`requiredCount` 一致性**：安装派工会按 `RetrofitDef.requiredCount` 设置 `job.count`（`<=0` 按 1 兜底）；安装执行阶段按该数量真实消耗零件，并在数量不足时以 `Incompletable` 失败保护，避免材料漏洞。
- **卸载执行器**：新增 `JobDriver_RetrofitUninstallBuilding`，小人前往目标工作台执行拆卸工时，完成后调用 `CompRetrofittable.RemoveRetrofit()`。
- **物品返还**：卸载完成后按 `requiredCount` 返还 `requiredPart`，并按 `stackLimit` 拆堆后在目标工作台交互格附近落地（`GenPlace.TryPlaceThing(..., ThingPlaceMode.Near)`）。
- **解构建筑时的改装件返还**：玩家对工作台执行**拆除**（`DestroyMode.Deconstruct`）时，`CompRetrofittable.PostDeSpawn` 会对每条 **`RetrofitState.Installed`** 的改造，按其 `requiredPart` 与 `requiredCount`（超过 `stackLimit` 则拆成多次生成）在交互格附近落地，逻辑与卸载工一致，且因小人卸载会先 `RemoveRetrofit`，**不会双掉**。**折叠/卸载进包**走 `Vanish` 仅 `DeSpawn`，内层建筑保留改装存档，**不会**在此处额外生成套件。
- **Def 接线**：新增 `DMSNF_RetrofitUninstallBuilding` 的 `JobDef` 与 `WorkGiverDef`；`DMSNFDefOf` 新增对应 `JobDef` 引用；中文键值新增 `DMSNF_Retrofit_State_Uninstall`。
- **兼容与缓存**：卸载最终调用 `RemoveRetrofit()`，因此会继续复用 `RecacheStats()`、自动化缓存更新与设施重连通知链路，电力与设施链接行为与安装保持一致。

### 1.5 改造 UI 与贴图路径

当前主流程为：**单个 `Command_Action` 打开浮动菜单**，每条改造对应一项 `FloatMenuOption`。贴图与物品「地上/背包里长什么样」可分开配置。

#### 浮动菜单左侧小图标（每条改造）

- **`RetrofitDef.uiIconPath`（可选）**：`ContentFinder` 路径，相对各加载包下的 **`Textures/`**（勿写 `Textures/` 前缀），例如 `UI/DMSNF_RetrofitMenu/Automation`。
- **`RetrofitDef.GetMenuUiIcon()`**：首次解析时若 `uiIconPath` 非空则尝试加载该纹理；失败或为空则回退到 **`requiredPart.uiIcon`**（来自改装零件 `ThingDef` 的图形）；再不行则 **`BaseContent.BadTex`**。结果缓存在 Def 侧（`[Unsaved]` 字段）。
- **数据**：`1.7/Defs/RetrofitDefs/DMSNF_RetrofitDefs.xml` 为各条改造配置 `uiIconPath`；专用贴图目录为 **`Textures/UI/DMSNF_RetrofitMenu/`**（与 `Things/Resource/RetrofitParts/` 下的物品贴图可独立替换）。
- **已移除**：原 `RetrofitDef.iconPath` 字段（历史上从未被代码读取）已删除，避免与真实逻辑混淆。

#### 主按钮「改装组件管理」（打开菜单）

- **默认贴图**：`Retrofit/UI/RetrofitGizmoTextures.cs` 在 `[StaticConstructorOnStartup]` 中加载 **`UI/DMSNF_RetrofitGizmo`**；若文件缺失则回退 **`TexCommand.Install`**。
- **文件位置**：`Textures/UI/DMSNF_RetrofitGizmo.png`（替换该文件即可更换全模组默认主按钮图）。
- **按建筑覆盖**：在 **`CompProperties_Retrofittable`** 上可选 **`mainGizmoIconPath`**（同样为相对 `Textures/` 的路径）。`CompRetrofittable.MainGizmoIcon()` 优先使用该路径，否则使用上述默认贴图。
- **已移除**：历史上用于「每改造单独一个 Gizmo」的 **`Gizmo_Retrofits`** 类已删除；当前仅保留单按钮 + 浮动菜单流程。

#### 改装零件物品（ThingDef）贴图

- 各 `DMSNF_RetrofitPart_*` 在具体 `ThingDef` 上覆盖 **`graphicData.texPath`**，指向 **`Things/Resource/RetrofitParts/<后缀>`**；抽象父类 **`DMSNF_RetrofitPartBase`** 仍保留占位用 `texPath`，不在此重复列举。

### 1.6 XML 补丁文件布局（LoadFolders 与命名）

Retrofit 相关 XPath 补丁**按主题拆成多个文件**，且 **`1.7/Patches/`** 与 **`LoadFolders.xml`** 中后续文件夹（城塞工业等）下的 **`Patches/`** 内，**不得使用相同的相对路径文件名**：RimWorld 会将同名文件视为同一逻辑路径，**列表中靠后的加载文件夹会覆盖前者**，导致只生效最后一份（曾为「仅 Citadel 几条补丁生效、原版台无 Retrofit」的根因）。

**`LoadFolders.xml`（仓库根目录）与磁盘目录名**

条件加载使用 **`IfModActive` 的 packageId**（与 Steam/About 中依赖模组一致），但 **`li` 指向的路径必须是本仓库内真实存在的文件夹名**。当前约定如下（与磁盘一致；若改名须同步改 `LoadFolders.xml`）：

| `IfModActive` | 实际加载路径（相对模组根） |
|---------------|---------------------------|
| `Aoba.Fortress.Industrial` | `1.7/Mods/Fortifications - Industrial` |
| `Aoba.Fortress.Industrial.Citadel` | `1.7/Mods/Fortification Industrial - Citadel` |

若此处路径写成与磁盘不符的占位名（例如与 packageId 同名的 `Aoba.Fortress.Industrial` 文件夹），则整段子包不会加载，表现为城塞工业相关补丁（含 **`FT_transformer` 的 `linkableFacilities`**）全部失效。

**模组内简体中文（`1.7/Languages/`）**

- 简中 **Keyed** 放在 `1.7/Languages/ChineseSimplified/Keyed/`；**ScenarioDef 等 Def 正文**以 `1.7/Defs/` 中文为源，英文由 `1.7/Languages/English/DefInjected/` 注入（与 Retrofit 等「Def 中文 + English 覆盖」一致）。
- **不要**再建并列目录 `ChineseSimplified (简体中文)` 且只放部分文件：当该目录存在时，游戏在选用「带括号的简体中文」语言时会**优先只读该目录**，不会回退到 `ChineseSimplified`，易导致 Keyed 未合并、界面仍显示英文（与 RimWorld `LoadedLanguage.AllDirectories` 的查找顺序有关）。

**主包 `1.7/Patches/`（示例）**

| 文件 | 内容摘要 |
|------|----------|
| `DMSNF_Patches_RetrofitableWorkbenches.Vanilla.xml` | 原版工作台 / 炉灶 / 发电机等：`CompRetrofittable` + `RetrofitWorkbenchProfile` |
| `DMSNF_Patches_RetrofitableWorkbenches.AutomatableVanilla.xml` | 机械加工台、精密装配台：`Automatable` 标签、`Building_WorkTableAutonomous`、`ModExtension_AutoWorkTable`、机械柜 link 等 |
| `DMSNF_Patches_RetrofitableWorkbenches.DMSBuildings.xml` | 本模组 DMS 生产建筑补 `RetrofitWorkbenchProfile`（与 Def 内已有 comp 等配合） |
| `DMSNF_Patches_WorkGiverDef.xml` | `DMS_Operate` / `DMS_DoBill` 等（注释需与 `AutomatableWorkbenchSettingsDef` 一致） |

补充约束：`CompProperties_Retrofittable` 现已统一从 `allowAnyRetrofit=true` 迁移到显式 `retrofits` 白名单；白名单负责边界，`RetrofitWorkbenchProfile.capabilityTags` 与 `RetrofitDef.requiredTagGroups` 负责适配过滤，避免新增 RetrofitDef 时自动外溢到全部兼容台子。

**条件加载子包（文件名均带后缀，避免与主包冲突）**

以下路径以 **`LoadFolders.xml`** 中实际挂载的目录为准（见上表）：

- `1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressIndustrial.xml`：`IfModActive="Aoba.Fortress.Industrial"` 时加载。含 FT 化学台、混凝土搅拌机、**TableMachining / FabricationBench 的 `FT_transformer` link** 等；城内多块操作用 **`PatchOperationSequence`** 分组。
- `1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_AutomatableWorkbenchSettings.FortressIndustrial.xml`：向 **`DMSNF_AutomatableWorkbenchSettings`** 追加 **`FT_TableConcreteMixer`**。
- `1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_WorkGiverDef.FortressIndustrial.xml`：`DMS_Operate` 追加混凝土搅拌机（若与主包补丁同名会覆盖主包整文件，故独立命名）。
- `1.7/Mods/Fortification Industrial - Citadel/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressCitadel.xml`：`IfModActive="Aoba.Fortress.Industrial.Citadel"` 时加载。Citadel 专属 FT 建筑 Retrofit 补丁。

**CE Patch 约束（防回归）**

- 不要在“可能 0 命中”的 XPath 上直接使用 `PatchOperationAdd` 创建节点（例如 `... and not(modExtensions)`）。当目标 Def 已有该节点时会直接报 `Patch operation ... failed`。
- 对“可能存在/不存在”的节点创建，优先用 `PatchOperationConditional` 包裹创建步骤；或只在已存在父节点时做防重追加。
- 推荐顺序：comp 防重注入 -> （可选）条件创建 `modExtensions` -> profile 防重追加。
- 每次写 CE 兼容补丁前，先读取目标 Def 实际结构（本地 CE 版本），再决定 XPath 条件，避免按猜测写补丁。

#### CE Patch 写法示例（按目标 Def 结构分支）

**Scenario A：目标 Def 已有 `modExtensions`（例如 `DMS_TableAmmoPrinter`）**

何时使用：你已确认目标 Def 恒定包含 `modExtensions`。  
原因：直接在现有节点上做防重追加，避免多余创建步骤。

```xml
<Operation Class="PatchOperationAdd">
  <xpath>Defs/ThingDef[defName="DMS_TableAmmoPrinter" and modExtensions and not(modExtensions/li[@Class="DMS.NF.Retrofit.RetrofitWorkbenchProfile, DMSNF"])]/modExtensions</xpath>
  <value>
    <li Class="DMS.NF.Retrofit.RetrofitWorkbenchProfile, DMSNF">
      <capabilityTags>
        <li>Mechanical</li>
        <li>Electric</li>
      </capabilityTags>
    </li>
  </value>
</Operation>
```

**Scenario B：目标 Def 可能没有 `modExtensions`（例如 `AmmoBench`）**

何时使用：你无法保证所有版本都已有 `modExtensions`。  
原因：先条件创建，未命中不报错；再执行防重追加。

```xml
<Operation Class="PatchOperationConditional">
  <xpath>Defs/ThingDef[defName="AmmoBench" and not(modExtensions)]</xpath>
  <match Class="PatchOperationAdd">
    <xpath>Defs/ThingDef[defName="AmmoBench"]</xpath>
    <value><modExtensions /></value>
  </match>
</Operation>
<Operation Class="PatchOperationAdd">
  <xpath>Defs/ThingDef[defName="AmmoBench" and modExtensions and not(modExtensions/li[@Class="DMS.NF.Retrofit.RetrofitWorkbenchProfile, DMSNF"])]/modExtensions</xpath>
  <value>
    <li Class="DMS.NF.Retrofit.RetrofitWorkbenchProfile, DMSNF">
      <capabilityTags><li>Crafting</li></capabilityTags>
    </li>
  </value>
</Operation>
```

**Scenario C：目标 Def 已有 `comps`，但缺 Retrofit comp**

何时使用：目标 Def 已明确有 `comps` 节点。  
原因：直接做 comp 防重注入即可。

```xml
<Operation Class="PatchOperationAdd">
  <xpath>Defs/ThingDef[defName="SomeBench" and comps and not(comps/li[@Class="DMS.NF.Retrofit.CompProperties_Retrofittable"])]/comps</xpath>
  <value>
    <li Class="DMS.NF.Retrofit.CompProperties_Retrofittable">
      <retrofits>
        <li>DMSNF_Retrofit_Automation</li>
      </retrofits>
    </li>
  </value>
</Operation>
```

**Scenario D：目标 Def 可能没有 `comps`**

何时使用：老版本或第三方 Def 结构不稳定。  
原因：先条件创建 `comps`，再执行 comp 防重注入。

```xml
<Operation Class="PatchOperationConditional">
  <xpath>Defs/ThingDef[defName="SomeBench" and not(comps)]</xpath>
  <match Class="PatchOperationAdd">
    <xpath>Defs/ThingDef[defName="SomeBench"]</xpath>
    <value><comps /></value>
  </match>
</Operation>
<Operation Class="PatchOperationAdd">
  <xpath>Defs/ThingDef[defName="SomeBench" and comps and not(comps/li[@Class="DMS.NF.Retrofit.CompProperties_Retrofittable"])]/comps</xpath>
  <value>
    <li Class="DMS.NF.Retrofit.CompProperties_Retrofittable" />
  </value>
</Operation>
```

#### 错误示例与原因

下面写法在目标已存在 `modExtensions` 时会 0 命中，导致 `PatchOperationAdd` 报错：

```xml
<Operation Class="PatchOperationAdd">
  <xpath>Defs/ThingDef[defName="DMS_TableAmmoPrinter" and not(modExtensions)]</xpath>
  <value><modExtensions /></value>
</Operation>
```

结论：`PatchOperationAdd` 只适合“必须命中”的创建路径；对于“可能命中不到”的路径，应改用 `PatchOperationConditional` 或避免该创建步骤。

**C# 主入口**：`Retrofit/Harmony/HarmonyPatches_Retrofit.cs`（`PatchAll` + Fortified 手工 Patch）；地图组件注入见同目录 **`MapInject_MapComponent_DMSNF.cs`**。

---

## 2. 自动化特殊实现 (DMSNF_Retrofit_Automation)

自动化改造（让工作台无人看管也能自动运行任务）基于 `Fortified.Building_WorkTableAutonomous` 类，属于高频 Tick 消耗大户。为了兼顾原版行为和极致性能，采用了以下非常规方案：

### 2.1 已自动化工作台实例的 O(1) 缓存（`AutomatableBenches`）
判断**某张地图上的具体工作台 Thing**是否已安装自动化改造（`DMSNF_Retrofit_Automation`）时，使用静态 **`AutomatableBenches`**（`HashSet<Thing>` + 引用相等比较器）做 **O(1)** 成员检测；集合在 **`RecacheStats` → `UpdateAutomationCache`** 中随安装/拆除同步（成员变化时通知设施，与 §1.1 / 概要表「机械柜自动链接」行一致）。新游戏/读档时由 **`Game.ClearCaches`** Postfix 清空，避免旧 Thing 强引用和跨档残留。
- 与 **Tick Prefix 短路**、**机械柜链接门控**、**`ShouldBlockDoBill`** 等配合，热路径上无需对全图工作台逐台解析 `CompRetrofittable` 才能判定「是否已自动化」。
- **与安装/卸载改造派工区分**：**`WorkGiver_RetrofitBuilding` / `WorkGiver_RetrofitUninstallBuilding`** 枚举的是 **`MapComponent_DMSNF.PendingInstall` / `PendingUninstall`**（运行时 `HashSet`）；安装工在 **`PotentialWorkThingsGlobal`** 中**不**调用 `GenClosest`，零件可达性仅在 **`HasJobOnThing` / `JobOnThing`** 中计算。

**哪些建筑算「可自动化工作台」**：由 **`AutomatableWorkbenchSettingsDef`**（`defName`=`DMSNF_AutomatableWorkbenchSettings`，XML：`1.7/Defs/RetrofitDefs/DMSNF_AutomatableWorkbenchSettings.xml`）的 **`automatableBenches`** 列表驱动；`DMS_Operate_AutomationRetrofitHelper` 在首次访问时将该列表填入 `HashSet<ThingDef>`。城塞工业下的 **`FT_TableConcreteMixer`** 由 **`1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_AutomatableWorkbenchSettings.FortressIndustrial.xml`**（`IfModActive="Aoba.Fortress.Industrial"`）向同一 Def 追加。启动时 **`AutomatableWorkbenchSettingsValidator`** 会校验 Def 是否存在、列表是否为空或含 null。扩展第三方工作台时：补丁追加 `automatableBenches` 的 `<li>`，并确保 **`DMS_Operate`** 的 **`fixedBillGiverDefs`** 与 **`RetrofitWorkbenchProfile`** 的 **`Automatable`** 标签已配齐。

### 2.2 Transpiler / Delegate 替换（Tick 前缀路径无反射 Invoke）
为了修复基类缺失和强制调用内部逻辑，之前的版本大量使用了 `.Invoke(new object[]{})` 这样的反射方式，导致高频触发 GC 压力。
- 重构后采用了 Harmony 的开放实例委托 `AccessTools.MethodDelegate`。
- 将被保护的内部方法缓存为委托（如 `TickIntervalAction`），**在该 Tick 前缀调用链上**不再使用反射 `Invoke`，避免由此产生的装箱与分配；其它子系统（UI、工作扫描等）仍可能有常规模组分配，与文档开篇表述一致。

### 2.3 基于 Harmony Prefix 的“暴力短路”优化 (Tick Suppression)
**机制与挑战**：
游戏引擎会在 XML 里读取 `<tickerType>Normal</tickerType>` 来强制将工作台压入每秒 60 次更新的高频队列，这是让自动化功能运作所必需的。然而，这导致玩家**未安装**自动化改装时，所有此类工作台也会进入高频死循环（运行无意义的 Effecter 动画与计时器），极大拖累游戏性能。

**短路解法**：
- 为 `Fortified.Building_WorkTableAutonomous` 的 `Tick()` 编写了一个 Harmony **Prefix**。
- 一旦进入 `Tick`，Prefix 会极其迅速地执行 O(1) 缓存查询：**该工作台是否安装了自动化改装？**
- 如果**没有安装**：Prefix 直接 `return false`！
- **效果**：这会在微秒级别瞬间截断当前帧的方法执行，跳过 Fortified 长达数百行的无用耗能逻辑。同时，由于 Harmony 的机制限制，即便 Prefix 阻断了原代码运行，后续的 **Postfix** 依然会被触发。因此我们绑定在 Postfix 上的 `Tick_Postfix` (用于按前文公式更新空闲/工作时的耗电状态) 依然能完美执行。

这是 RimWorld 引擎底层限制下的最优解，实现了未安装自动化模块时极近于 0 的额外性能开销。

### 2.4 适用工作台白名单

- 可进行自动化改装的工作台由 **`AutomatableWorkbenchSettingsDef`**（`DMSNF_AutomatableWorkbenchSettings`）的 **`automatableBenches`** 定义；运行时由 **`DMS_Operate_AutomationRetrofitHelper`** 读入 `HashSet<ThingDef>`。需与 `RetrofitDef DMSNF_Retrofit_Automation` 的 `requiredTagGroups`（含 `Automatable`）、`DMS_Operate` 的 **`fixedBillGiverDefs`**，以及 **`1.7/Patches/DMSNF_Patches_RetrofitableWorkbenches.AutomatableVanilla.xml`**（及城塞工业子包中的相关补丁）保持一致。
- 当前包含：**TableMachining**、**FabricationBench**、**FT_TableConcreteMixer**（后者由城塞工业补丁追加至设置 Def 与 `DMS_Operate`）。

### 2.5 机械柜（DMS_MachineCabinet）仅对已改装工作台可链接

- 通过 XML 为上述可自动化工作台的 **linkableFacilities** 增加 **DMS_MachineCabinet**，使安装自动化改装后可以链接机械柜以享受品质/效率加成。
- 通过 **Harmony Patch**（`Patch_CompAffectedByFacilities_DMSMachineCabinetRequireRetrofit`）在 **CompAffectedByFacilities.CanLinkTo** 与 **IsValidFacilityForMe** 上做判定：当设施为 DMS_MachineCabinet 且建筑为可自动化工作台时，**仅当该建筑已列入 AutomatableBenches（即已安装自动化改装）** 才允许链接；未改装时返回 false，无法形成或维持链接。与变压器补丁共用 **`CompAffectedByFacilities_LinkGate.PrefixDenyUnlessAllowed`** 骨架，减少重复 Prefix 逻辑。
- 效果：未改装时工作台无法链接机械柜；改装后可以链接，且若之后拆除自动化改装，已有机械柜链接会因 IsValidFacilityForMe 变为 false 而在重连逻辑中被移除。
- **性能**：CanLinkTo / IsValidFacilityForMe 由事件驱动（RelinkAll、放置预览等）调用，非每 tick；判定使用 ThingDef 引用与 `HashSet<ThingDef>`/`HashSet<Thing>`，O(1)，无字符串比较，无额外分配。

### 2.6 变压器（FT_transformer）仅对安装变频驱动系统（VFD）的工作台可链接

- **适用改造**：`DMSNF_Retrofit_VFD`（变频驱动系统），要求工作台具备 **Electric** 与 **Mechanical** 能力标签（如机械加工台、精密装配台）。
- **设施来源**：城塞工业模组（packageId **`Aoba.Fortress.Industrial`**）中的 **FT_transformer**（变压器柜），提供 `WorkTableWorkSpeedFactor` 等加成；为跨模组 `ThingDef`，未加载该模组时 `DefDatabase` 无此 Def，相关 Harmony 判定直接跳过。
- **实现方式**：通过 XML 为可安装 VFD 的工作台（当前为 TableMachining、FabricationBench）在 **linkableFacilities** 中增加 **FT_transformer**（文件 **`1.7/Mods/Fortifications - Industrial/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressIndustrial.xml`**，须由 **`LoadFolders.xml`** 正确挂载该文件夹，见 §1.6）；通过 **Harmony Patch**（`Patch_CompAffectedByFacilities_TransformerRequireVFD`）在 **CompAffectedByFacilities.CanLinkTo** 与 **IsValidFacilityForMe** 上做判定：当设施为 FT_transformer 且建筑带有 CompRetrofittable 时，**仅当该建筑已安装 DMSNF_Retrofit_VFD** 才允许链接，未安装时返回 false。Prefix 结构与机械柜补丁同样经 **`CompAffectedByFacilities_LinkGate`** 统一。
- **自动链接/解除**：**UpdateAutomationCache** 仅在 **AutomatableBenches** 成员集合实际变化时 **Notify_ThingChanged**；**RecacheStats** 在自动化路径未通知时（如仅 VFD 等非自动化改造变更）再 **Notify_ThingChanged** 兜底，从而在改造安装/拆除后触发 RelinkAll；安装 VFD 后旁边已存在的变压器会自动链接，拆除 VFD 后链接会解除。
- **性能**：与机械柜相同，判定为事件驱动；VfdDef / TransformerDef 懒加载，FT_transformer 缺失时 GetNamedSilentFail 返回 null，补丁逻辑直接跳过。

---

## 3. 自动化改装品质（已实现）

### 3.1 问题

自动化流程中，产物在 **Finish(handler)** 里由 `GenRecipe.MakeRecipeProducts(recipe, handler, ...)` 生成，原版按 **handler**（接「完成」任务 FFF_FinishAutonomousBill 的小人）的 `recipe.workSkill` 等级决定品质。接「完成」的往往是任意空闲殖民者（手艺/智力可能很低），导致产物品质极差。

### 3.2 已实现：限制「完成」任务接取者

- **做法**：仅当殖民者满足 **当前清单配方的技能要求** 时，才允许其接 **FFF_FinishAutonomousBill**；不满足则不发该 Job（`JobOnThing` 将 `__result` 置为 null，`HasJobOnThing` 将 `__result` 置为 false）。
- **实现位置**：`Patch_Fortified_DoAutonomousBill_FinishSkillRequirement`，对 `Fortified.WorkGiver_DoAutonomousBill` 的 `JobOnThing` / `HasJobOnThing` 打 **Postfix**；仅当工作台在 **AutomatableBenches** 中（即已安装自动化改装）且当前为「完成」分支时做 `activeBill.recipe.PawnSatisfiesSkillRequirements(pawn)` 检查。
- **效果**：每一个已安装自动化改装的工作台（机械加工台、精密装配台、FT_TableConcreteMixer 等）产出的品质均由满足配方技能的小人决定。
- **注意**：若全殖民地无人满足该配方技能，则无人能完成该次制造，需玩家提升技能或指派合适小人。

---

## 4. 设施链接（机械柜与变压器）：实现与状态

机械柜与变压器等设施链接涉及两类问题：实际链接行为（已实现）与引导线绘制（沿用原版，放置蓝图时显示）。

### 4.1 改装完成后旁边机械柜不自动链接 → 已修复

**原现象**：先放置工作台、旁边有机械柜，再对该工作台做自动化改装，机械柜不会自动连上；只有卸下机械柜再安装才能链接。

**成因简述**：原版 `CompAffectedByFacilities` 仅在 **PostSpawnSetup**、**Notify_FacilityDespawned**、**Notify_LOSBlockerSpawnedOrDespawned**、**Notify_ThingChanged** 时调用 **RelinkAll()** → **LinkToNearbyFacilities()** 重新扫描并建立链接。此前在安装/拆除自动化改装时只更新了 **AutomatableBenches**，没有通知该建筑的 **CompAffectedByFacilities**，故 RelinkAll 从未被触发。

**已实现**：**UpdateAutomationCache** 仅在集合 **Add** / **Remove** 实际改变 **AutomatableBenches** 时调用 **Notify_ThingChanged()**。**RecacheStats** 在自动化路径未触发该通知时调用 **Notify_ThingChanged()** 一次（避免与自动化路径重复 Relink），因此非自动化改造（如 VFD）仍会刷新设施链接。旁边已存在的机械柜在自动化改装后自动链接、拆除后解除；变压器同理。当前未对 **PotentialThingsToLinkTo** 做任何过滤，RelinkAll 使用的候选列表完整包含机械柜与变压器等。

**性能**：仅在安装/拆除改造时执行，每台建筑每次改装约一次 GetComp + 一次 Notify_ThingChanged（内部为一次 RelinkAll），非 tick 级，可忽略。

### 4.2 链接线在放置蓝图时绘制（设计如此，不修改）

**设计意图**：链接线应当在**放置蓝图时**由原版绘制，这样玩家在拖放工作台或设施（机械柜、变压器等）蓝图时就能看到“可链接设施”的引导线，从而知晓该建筑支持与哪些设施链接。无需对链接线做任何 Patch。

**原版行为简述**：引导线由原版 **PlaceWorker_ShowFacilitiesConnections.DrawGhost()** 调用 **DrawLinesToPotentialThingsToLinkTo** / **PotentialThingsToLinkTo(ThingDef, …)** 等决定候选并画线，仅依赖 Def 的 **linkableFacilities**，不区分是否已改装。因 XML 已为可自动化工作台加入 DMS_MachineCabinet、为可安装 VFD 的工作台加入 FT_transformer 等，放置蓝图时自然会显示对应引导线。

**当前状态**：不对绘制链接线做任何修改，完全沿用原版行为。实际能否链接仍由 **CanLinkTo** / **IsValidFacilityForMe**（2.5 机械柜、2.6 变压器等 Harmony Patch）控制：未满足改造条件时不可链接，满足后自动链接、拆除改造后自动解除。引导线仅作提示，与链接逻辑一致，无需额外实现。

---

## 5. 命名空间规范（全库约定）

代码审查（`CR-S2`，见 [TODO_CodeReview.md](./archive/TODO_CodeReview.md)）发现子目录命名空间使用不一致。统一约定如下：

- **新子目录**：一律使用 `DMSNF.<目录名>` 子命名空间（如 `DMSNF.SpaceProject.LaunchComplex`、`DMSNF.ColonialOffice.Harmony`）。
- **已平铺目录**：以下目录保持现状（namespace `DMSNF`），**不迁移**，避免牵动 20+ 处 XML 反射引用与全部 using 语句：`AutoFacilities`、`Biological`、`CompProperties`、`Items`、`Security`。
- **Retrofit 独立命名空间**：`DMS.NF.Retrofit`（及 `DMS.NF.Retrofit.*` 子命名空间）继承自 DMS 母模组命名空间体系，被 Def 根节点、xpath 谓词、driverClass 深度依赖，**保持不动**。
- **SpaceProject 例外（`SP-001`）**：`Source/DMSNF/SpaceProject/` 按 PioneerFrameworkLite（PFL）的分层约定组织，**架构层目录不参与命名空间**：目录是 `Gameplay/{Launch,LaunchComplex,EngineTesting,Program}`、`Platform/Defs`、`Presentation/Windows`、`Debug`，命名空间只取功能名 `DMSNF.SpaceProject.<功能>`；`Platform/Defs`、`Debug` 用根命名空间 `DMSNF.SpaceProject`。窗口按所属功能取命名空间（如 `Presentation/Windows/Dialog_EngineTestStand.cs` → `DMSNF.SpaceProject.EngineTesting`），参照 PFL `Presentation/Windows/Window_RocketAssemblerC.cs` 的 `namespace PioneerFramework.GroundAssembly`。此例外只覆盖 `SpaceProject`，其他模块仍按上面的通用规则。
- **例外**：因 XML 反射引用（`Class="..."` / `thingClass` / `compClass`）按全限定名解析，任何已发布类的命名空间改动必须同步全部 XML 引用并做 Grep 回归。
