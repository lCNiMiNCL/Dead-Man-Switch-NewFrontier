# TODO - CodeReview

> **归档说明**：本文为历史归档，非当前依据（2026-12-17 归档）。当前待办见 [TODO.md](../../TODO.md)；相关当前文档见 [ColonialOffice.md](../ColonialOffice.md)、[RailAutomation.md](../RailAutomation.md) 等。文中 `1.6/` 为审查当时路径（现为 `1.7/`），`feat/...` 为当时分支名，已删除/重命名的文档仅作历史引用。

上一轮全量代码审查发现的问题清单。按严重度分组，每条带优先级（P）、模块标签与代码链接。

> 审查时间：2026-08-01
> 审查范围：`Source/DMSNF/` 全部 .cs、`1.6/Defs`（历史路径）、`1.6/Patches`、`1.6/Mods`、`1.6/Languages`、`Docs/`
> 方法：并行代码审查 + 对照原版源码/反编译校验 RimWorld 1.6 原生 API

> ⬜待办 🔵进行中 🟡待验证 ✅已完成 ⚪已废弃
> P0 影响正确性，优先处理 ｜ P1 架构改进 ｜ P2 清理简化 ｜ P3 命名与文档

**进度概览**：共 63 条（3 Critical / 42 Major / 18 Minor），✅ 已解决 62 条，⚪ 已废弃 1 条（`CR-M18`），🟡 待验证 0 条，⬜ 待处理 0 条。本次（2026-08-02）分 6 批次完成全部剩余待办：性能优化（`CR-P1`~`CR-P5`、`CR-M8`/`CR-M9`）+ ColonialOffice 兼容健壮性（`CR-X1`/`CR-M1`~`CR-M3`/`CR-M5`/`CR-M6`）+ XML 加固（`CR-X3`）+ 结构重构（`CR-S2`~`CR-S4`/`CR-S6`）+ 模块清理（`CR-M13`~`CR-M16`）+ 低优先级收尾（`CR-M10`~`CR-M12`/`CR-M17`，`CR-M18` 废弃）。当晚复查（READY WITH WARNINGS）：修复 `QuotaPerUnitForDef` null key 短路、`MapFromTileOrFallback` 守卫返回 null（调用点均兜底）、`Comp_ImprovedDeepDrill` 字段初始化器改用 `NeverUsedTick` 常量、Docs（AutoFacilities_Introduction/DeepDrill_Retrofit_Design/Implementation_Guide/ColonialOffice）旧类名与旧 API 同步。 后续 `CR-C2` 与 `CR-T1` 已完成游戏内/翻译实测，CodeReview 全部闭环。

| 优先级 | 含义 | 待处理 |
|--------|------|--------|
| P0 | 影响正确性 | 0（全部完成 + 已验证） |
| P1 | 架构改进 | 0 |
| P2 | 清理简化 | 0 |
| P3 | 命名与文档 | 0 |

---

## 2026-11-20 · 纯净边疆清理（⚪已废弃，非原审查条目）

2026-11 清理批次（NF-…）第一批内容删减。六条均为**设计淘汰**，不是缺陷修复，故不占原 63 条编号。

### NF-1 | ⚪已废弃 | 模块：SpaceLaunch | 类别：功能淘汰
- **删除内容**：`JobDriver_RebuildRocket.cs`、`WorkGiver_RebuildRocket.cs`、`RocketRebuildCost.cs`、`RocketRebuildFrameUtility.cs`、`RocketRebuildResourceUtility.cs`、`Patches/RocketReturnedRebuildPatch.cs`、`DMSNFLaunchPadDefOf.cs`；Def `DMSNF_RebuildRocket`（JobDef + WorkGiverDef）、`DMSNF_DesignateRebuildRocket`；`DMSNF_LaunchPad_Keys.xml` 中 18 条重建专用 key（中英）。
- **原因**：重建链已由 `PioneerFrameworkLite` 的 `Gameplay/GroundAssembly` 承接（`PF_RebuildRocket` / `CompRocketAssembler`），与本仓库旧实现同源。`JobDriver_RebuildRocket` 逐行比对差异仅命名空间、工具类名与常量。
- **未删部分**：发射台 `Building_DMSNFLaunchpadS/L`、`CenteredFuelingPortUtil`、燃料口补丁与发射特效保留。返回舱与回收链随后按 `NF-4` 一并删除。
- **验证**：`tools/rebuild-dll.ps1` 重建 `Assemblies/DMSNF.dll`，0 warning / 0 error。

### NF-2 | ⚪已废弃 | 模块：Hediffs / Biological | 类别：功能淘汰
- **删除内容**：`HediffDef DMSNF_BZ_Poisoning`、毒气 `ThingDef DMSNF_BZ`（含 `DMS.FILL` 抽象基类）、弹丸 `DMSNF_AnestheticGasShell`、`DamageDef DMSNF_BZ`、`Source/DMSNF/Biological/Biological.cs`（`CompBiologicalWeaponization` + `CompBiological`）。
- **原因**：唯一发射器 `DMSNF_AnestheticGas_Grenade_Launcher` 早已整段注释（标注「暂时搁置」），弹丸无任何武器引用，整条链是死代码。注意不能只删 hediff——毒气云的 comp 会因找不到 `hediff` 而在加载期报错。
- **保留**：`Biological/IngredientValueGetter_NutritionOrUnit.cs`（与毕兹无关）。

### NF-3 | ⚪已废弃 | 模块：Royalty | 类别：功能淘汰
- **删除内容**：`1.7/Defs/Royalty/Permits.xml`（整目录）、`HediffDef DMS_Advancedbandwidthprotocol`。
- **原因**：「额外带宽支援」permit 按官阶给 8/16/24/32/40/48 MechBandwidth，依赖 Fortified 的 `RoyalTitlePermitWorker_Bandwidth` 与 `BandwidthSupportExtension`；与接入 PFL 后的机械体系不再兼容。同目录 3 条已注释的旧 permit（无人机编队轰炸、轨道急促射/效力射）一并清除。
- **确认**：全仓库无 C#、无 Keyed 文案引用该 permit 或该 hediff；`DMS_WarrantOfficer` 等官阶在本仓库无 `RoyalTitleDef` 定义（由外部派系 Mod 提供），删除不影响头衔链。

### NF-4 | ⚪已废弃 | 模块：SpaceLaunch | 类别：功能淘汰
- **删除内容**：`RocketBoosterReturnUtility.cs`、`MapComponent_DMSNFRocketBoosterReturnScheduler.cs`、`Patches/PlaceWorker_NotUnderRoof_DrawGhost_Patch.cs`、`DMSNF_RocketReturned.xml`（3 个回收舱 ThingDef）、`DMSNF_RocketSkyfallers.xml` 中 6 个 `*_Booster` 坠落物；`CenteredFuelingPortUtil` 的 `IsRocketReturnedFirstStage` / `GetRocketDefNameFromReturned` / `CanRebuildOnPad`；`Building_DMSNFLaunchpadS/L` 中的 `TrySpawnReturnedBooster` 调用；`MapInject_LaunchBlastFXPatch` 中的 scheduler 注入；`PlaceWorker_NeedsFuelingPortPatches` 的回收舱放置分支；`DMSNF_LaunchPad_Keys.xml` 剩余 4 条回收/引导 key。
- **原因**：`NF-1` 删掉重建入口后，回收舱已无任何消费者（能落地、不能重建，只能当摆设），按「不留半截功能」原则整链移除。PFL 自己有 `CompReturnedBooster` + `RocketRecoveryDef`，回收同样归框架。
- **取舍**：**不考虑旧存档兼容**。存档中已存在的回收舱 ThingDef、`DMSNFBoosterReturned` 文本与 scheduler 组件一并失效，加载会报 missing def/component 错误，接受。
- **保留**：发射台本体与 `MapComponent_DMSNFLaunchBlastFX`（冲击波特效）、`MapInject_LaunchBlastFXPatch`（仍负责注入特效组件）。
- **验证**：`tools/rebuild-dll.ps1` 0 warning / 0 error；`validate_config.py` 全绿。

### NF-5 | ⚪已废弃 | 模块：ImprovedDeepDrill | 类别：功能淘汰
- **删除内容**：`Source/DMSNF/ImprovedDeepDrill/`（`Comp_ImprovedDeepDrill.cs`、`DMSNFImprovedDeepDrillDefOf.cs`、`JobDriver_OperateImprovedDeepDrill.cs`、`WorkGiver_ImprovedDeepDrill.cs`）、`CompProperties/CompProperties_ImprovedDeepDrill.cs`；Def `DMSNF_Improved_Deep_Drill`；`JobDef OperateImprovedDeepDrill`、`WorkGiverDef DrillImproved`；英文 DefInjected 两条；贴图 `Textures/Things/Building/Improved_Deepdrill.png`。
- **原因**：整座建筑与配套的工作类型/任务驱动一起淘汰，不再保留「改良深钻井」这条产线。
- **连带影响**：`DeepDrill_Retrofit_Design.md` 原先以 `CompImprovedDeepDrill` 的 9 格扫描作为参考实现，该参考已不存在，草案需重做（文档已加作废说明）。自动深钻 `DMSNF_DeepDrill_Auto` / `CompAutoMiner` 与本次删除无关，保留。
- **验证**：`tools/rebuild-dll.ps1` 0 warning / 0 error；`validate_config.py` 全绿。

### NF-6 | ⚪已废弃 | 模块：FoldableSolarArray | 类别：功能淘汰
- **删除内容**：`Source/DMSNF/FoldableSolarArray/`（`CompFoldableSolarArray.cs`、`CompProperties_FoldableSolarArray.cs`），以及 `DMSNF_Electricity.xml` 中 `<!-- 可折叠太阳能帆板 暂时搁置 -->` 整段注释块（原 96–235 行，含两个 ThingDef 与两处 `CompProperties_FoldableSolarArray` 引用）。
- **原因**：可折叠太阳能帆板整体搁置。两个 ThingDef（`DMSNF_Foldable_SolarArray` / `_Unfolded`）长期整段注释在 `DMSNF_Electricity.xml` 内、从未加载，因此这两个 comp 是没有任何活引用方的死代码；注释块删掉后，两者一并清零。
- **剩余**：`Textures/Things/Building/FoldableSolarArray/` 下 8 张四向贴图（`FoldSolarArray_*` / `FoldableSolarArray_*`）现已无任何引用方，暂留；两份历史缺陷记录（`archive/RailAutomation_Introduction.md` §12、`CR-S5`/`CR-M16`）保留为档案。
- **验证**：`tools/rebuild-dll.ps1` 0 warning / 0 error；`validate_config.py` 全绿。

### NF-7 | ⚪已废弃 | 模块：Items / Recipe | 类别：功能淘汰
- **删除内容**：ThingDef `DMSNF_GPTS`、`DMSNF_GravityWell_Module`；RecipeDef `DMSNF_Make_GPTS`、`DMSNF_Make_GravityWell_Module`、`DMSNF_Make_Shield_Core`；贴图 `Things/Resource/GPTS_icon.png`、`Things/Resource/GWM_icon.png`。合计 282 行注释块：`DMSNF_Item.xml` 第 4–63、130–160 行，`DMSNF_Recipe.xml` 第 6–75、78–137、139–199 行（均为删除前行号）。
- **原因**：三条材料线自 2026-03-28 起整段注释、从未加载；全仓无 Keyed / DefInjected / 研究 `unlocks` / `thingSetMaker` / 任务 / 补丁引用，两张图标仅被这两段注释的 `texPath` 引用。护盾核心配方产出的是 DMS 核心模组的 `BroadshieldCore`，删除后该物品仍由核心模组提供，本模组只是放弃本地生产入口。
- **连带**：`DMSNF_GPTS` 曾是势阱模块配方的原料，两条配方一并删除后无内部悬空引用；两个文件删除处的空行已整理。
- **取舍**：不再恢复这三条产线。如需取回，用本提交父版本或 `main` 中的同名文件历史。
- **验证**：`validate_config.py` 全绿，`265 defs` / `1009 Keyed` 数字不变（注释 def 本就不加载）；纯 XML/贴图变更，DLL 未重建。

### NF-8 | ⚪已废弃 | 模块：SpaceLaunch | 类别：功能移交
- **删除内容**：CV-3 / CV-1 的建造入口与建造数据（`designationCategory`、`costList`、`WorkToBuild`、`researchPrerequisites`、`constructionSkillPrerequisite`、`designationHotKey`、`placeWorkers`）；重型线 `DMSNF_Building_CV12R` / `CV8R` / `CV10R` 与 9 个对应 skyfaller；贴图 `SS_Rocket` / `NG_Rocket` / `CZ_Rocket` / `SSReturnCarbin` / `NGReturnCarbin` / `CZReturnCarbin`；英文 DefInjected 9 条；`PlaceWorker_NeedsFuelingPortPatches.cs`、`ThingDefExtensions.cs`、`CenteredFuelingPortUtil` 的 `IsHeavyRocket` / `CanLaunchFromPad` / `IsDMSNFRocket` / `IsVanillaPodLauncher`、中英 `DMSNF_LaunchPad_Keys.xml`。
- **原因**：火箭建造（选型、蓝图、放置校验）整体改由 PioneerFrameworkLite 承接；DMSNF 只保留发射台、燃料口居中与发射/离港特效。重型线同属 PFL 内容，DMSNF 不再重复提供。
- **保留**：两座发射台 `DMSNF_LaunchpadS/L`（小型台仍可建造）、`FuelingPortUtilityPatches`、`PlaceWorker_FuelingPortPatches`、发射特效、CV-3 / CV-1 的发射数据。控制终端与质量加速器按要求不动。
- **取舍**：PFL 接入前，CV-3 / CV-1 只能由开发者模式生成；本仓库不再有任何火箭建造入口。
- **验证**：Release 构建 + 89 项单测 + `validate_config.py` 全绿；`Assemblies/DMSNF.dll` 已重建。

---

## Critical（P0）

### CR-C1 | ✅ 已完成 | P0 | 模块：ColonialOffice | 类别：逻辑
- **标题**：CPCB 资质研究完成判定阈值错误，研究刚开始即判完成
- **备注**：2026-08-02 修复：`ResearchIsComplete` 改为 `return def.IsFinished`。对照原版源码校验 `ResearchManager.GetProgress` 返回累计研究点数（progress 字典以 baseCost 为钳制上限），原 `>= 0.999f` 在研究刚开始即满足；`IsFinished => ProgressReal >= Cost` 为原版标准判定。已编译通过，待游戏内验证。Phase A 验收通过：2026-08-12 A-1-1 + A-1-2 游戏内实测通过。
- **说明**：`ResearchIsComplete` 用 `GetProgress(def) >= 0.999f` 判定。经对照原版源码校验，`ResearchManager.GetProgress` 返回**累计研究点数**（非 0-1 归一化）。研究项目 baseCost 400-6000+，只要有 1 点进度即满足，导致全部 5 档 CPCB 资质的研究前置在研究刚开始时即判满足。应改为 `def.IsFinished` 或 `>= def.baseCost`。
- **代码链接**：`Source/DMSNF/ColonialOffice/Qualification/CpcbQualificationEvaluator.cs#L363-L372`

### CR-C2 | ✅ 已完成 | P0 | 模块：XML | 类别：兼容/逻辑
- **标题**：LoadFolders 引用 `1.6/Mods/Cinder` 但实际目录为 `Cinders of the Embergarden`
- **备注**：2026-08-02 修复：LoadFolders.xml:15 改为 `1.6/Mods/Cinders of the Embergarden`（不改目录名，避免同步多处）；`Retrofit_Compatibility_Whitelist.txt` 两处同名路径同步。XML 解析校验通过。同日实测仍失效，重查根因：**游戏目录安装副本（<RimWorld>/Mods/The-Deadman-s-Switch-New-Frontier，main 检出）未同步本次修复**（LoadFolders 仍指向 `1.6/Mods/Cinder`）；补丁内容经核对当前 Cinder 1.6 实际 defs 有效（`Cinder_AncientWorkstation` 存在、含 comps、无 modExtensions，全部 xpath 前提满足）。已整体同步到游戏目录，并已完成游戏内复测：Cinder 工作台 Retrofit 兼容补丁正常加载，改造入口/安装卸载无红字。
- **说明**：当 BreadMo.Cinders 激活时，DMSNF 无法加载 Cinder 工作台的 Retrofit 兼容补丁，导致 Cinder 工作台缺少改造能力，且无任何错误提示。
- **代码链接**：`LoadFolders.xml#L15`

### CR-C3 | ✅ 已完成 | P0 | 模块：Docs | 类别：文档/路径
- **标题**：文档引用 `支援服务实装归类设计.md` 但该文件不存在
- **说明**：当时的历史交接文档 `ColonialOffice_NewChat_Handoff.md`（已删除）第 5 行指引读者跳转到 Docs 下不存在的文件，影响维护者检索。
- **代码链接**：`Source/DMSNF/Docs/ColonialOffice_NewChat_Handoff.md:5`（历史路径，文件已删除）
- **备注**：2026-08-02 已删除该历史交接文档第 5 行对不存在文件的超链接引用。

---

## Major · 逻辑（P0）

### CR-L1 | ✅ 已完成 | P0 | 模块：ColonialOffice | 类别：逻辑
- **标题**：火力支援/工人队确认回调 `TryGet()` null NPE
- **备注**：2026-08-02 修复两处 `OrderForceTarget`（含清单未列的 FireSupport L460）：先取 `TryGet()` 局部变量判空，null 按配额不足处理，与 `AppendWorkerBlockingReasons` 语义一致。已编译通过。
- **说明**：异步回调中未对 `GameComponent_DMSNFColonialOfficeMateriel.TryGet()` 做 null 检查，状态变化时 NRE。
- **代码链接**：`Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs#L410-L419`

### CR-L2 | ✅ 已完成 | P0 | 模块：ColonialOffice | 类别：逻辑
- **标题**：`FairPawnGroupFill` 中 `Rand.PushState`/`PopState` 无 try/finally
- **备注**：2026-08-02 修复：主逻辑整体包入 try/finally，`PopState` 收入 finally，while 循环所有出口行为零变化。已编译通过。
- **说明**：中途异常会使 Rand 状态栈失衡，影响后续所有随机数。该 Prefix 替换原生 `ChoosePawnGenOptionsByPoints`。
- **代码链接**：`Source/DMSNF/ColonialOffice/Support/ColonialOfficeFairPawnGroupFill.cs#L46-L138`

### CR-L3 | ✅ 已完成 | P0 | 模块：ColonialOffice | 类别：逻辑
- **标题**：法令任务 `RandomElement()` 在空列表上抛异常
- **备注**：2026-08-02 修复：改用 `TryRandomElement`，空集合时跳过 Set。对照原版源码校验，`RandomElement` 空集合不抛异常但返回 default(null)，真实危害为 null asker 写入 Slate 致法令任务残缺。已编译通过。
- **说明**：全员倒下/被俘时 `AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists` 为空，委托板刷新崩溃。
- **代码链接**：`Source/DMSNF/ColonialOffice/Quest/ColonialOfficeDevQuestSpawn.cs#L39-L42`

### CR-L4 | ✅ 已完成 | P0 | 模块：ColonialOffice | 类别：逻辑
- **标题**：`MaterielEconomyRates.CategoryPeriodShare` 份额总和 >100%
- **备注**：2026-08-02 修复：七类份额归一化至 1.0（Tech 0.08 / FoodAndDrug 0.28 / RawMaterials 0.22 / Fabric 0.22 / ManufacturingEngineering 0.14 / Weapons 0.04 / Ammo 0.02），数值经确认。当前消费方 `MaxPerOrder` 无调用点（待接线代码），调参无线上影响。已编译通过。
- **说明**：CatRawMaterials 与 CatFabric 共用 case 各返 0.25，总和 1.23，使单类配额上限偏高。
- **代码链接**：`Source/DMSNF/ColonialOffice/Materiel/MaterielEconomyRates.cs#L70-L90`

### CR-L5 | ✅ 已完成 | P0 | 模块：SpaceLaunch | 类别：逻辑
- **标题**：`RocketBoosterReturnScheduler` 三 List 独立 Scribe 未校验等长
- **备注**：2026-08-02 修复：`PostLoadInit` 末尾追加三表等长断言，不一致时 `Log.Error` + 清空三表（丢弃未执行的助推器回收调度，无状态损坏）。已编译通过。
- **说明**：存档损坏/版本变更导致某 List 长度不一致时，每 tick 抛 `ArgumentOutOfRangeException`。应改为单 List<结构体> 或加载后断言等长。
- **代码链接**：`Source/DMSNF/SpaceLaunch/LaunchPad/MapComponent_DMSNFRocketBoosterReturnScheduler.cs#L63-L86`

### CR-L6 | ✅ 已完成 | P0 | 模块：SpaceLaunch | 类别：兼容
- **标题**：`FuelingPortGiverAtFuelingPortCell` Postfix 仅取首个 Building
- **备注**：2026-08-02 修复：改为遍历 `map.thingGrid.ThingsListAt(c)` 过滤 `IsDMSNFLaunchpad`（参考 RocketReturnedRebuildPatch 同款写法），保留 `__result != null` 早退。已编译通过。
- **说明**：火箭/返回舱停放在发射台 Position 时，首个 Building 可能是火箭而非发射台，导致重建按钮/放置校验失效。应遍历 ThingList。
- **代码链接**：`Source/DMSNF/SpaceLaunch/LaunchPad/Patches/FuelingPortUtilityPatches.cs#L56-L68`

### CR-L7 | ✅ 已完成 | P0 | 模块：SpaceLaunch | 类别：逻辑
- **标题**：`CurrentSkyfallerSpeed` 非反向 Skyfaller 硬编码 220 分母
- **备注**：2026-08-02 修复：分母 220 改为 `sf.ticksToImpactRange.max`。对照原版源码校验，`SkyfallerProperties.ticksToImpactRange` 为 IntRange 字段；与自身 def（max=320）对齐。纯视觉影响，已编译通过。
- **说明**：与 SkyfallerDef.ticksToImpactRange.max 无关联，大型火箭返回舱采样位置错误，影响尾焰尺寸/寿命。应统一使用 `ticksToImpactRange.max`。
- **代码链接**：`Source/DMSNF/SpaceLaunch/CompRocketExhaustTrail.cs#L220-L223`

### CR-L8 | ✅ 已完成 | P0 | 模块：SpaceLaunch | 类别：逻辑
- **标题**：`BuildNeedMap` 混用 `ThingDef.Named` 与 `GetNamedSilentFail`
- **备注**：2026-08-02 修复：5 处 `ThingDef.Named` 统一为 `DefDatabase<ThingDef>.GetNamedSilentFail`，`AddNeed` 已有 null 过滤，缺材静默跳过预装（与原 Plasfiber 行为一致）。已编译通过。
- **说明**：Tungsteel 等依赖模组未加载时 `Named` 抛 `KeyNotFoundException`，应统一用 `GetNamedSilentFail` 并过滤 null。
- **代码链接**：`Source/DMSNF/SpaceLaunch/LaunchPad/RocketRebuildFrameUtility.cs#L109-L119`

### CR-L9 | ✅ 已完成 | P0 | 模块：Hediffs | 类别：性能/逻辑
- **标题**：`HediffComp_GiveHediffsInRangeMech` 每 tick 在敌对分支分配新 List
- **备注**：2026-08-02 修复：改为直接复用 MapPawns 已缓存集合（same-faction 用 `SpawnedPawnsInFaction`，否则 `AllPawnsSpawned`）+ foreach/continue 过滤，删除每 tick `Where().ToList()` 分配与冗余别名，移除 `using System.Linq`。行为严格等价。已编译通过。
- **说明**：`Where(...).ToList()` 每 tick 分配，HediffComp 长期 tick 持续 GC 压力。应复用临时缓冲或避免 ToList。
- **代码链接**：`Source/DMSNF/Hediffs/HediffComp_GiveHediffsInRangeMech.cs#L39-L42`

### CR-L10 | ✅ 已完成 | P0 | 模块：ImprovedDeepDrill | 类别：兼容/可维护性
- **标题**：`WorkGiver_ImprovedDeepDrill` 硬编码 def 名字符串两处
- **备注**：2026-08-02 修复：新建 `DMSNFImprovedDeepDrillDefOf`（仿 DMSNFLaunchPadDefOf 风格）替换 3 处硬编码（含清单漏列的 L69 `JobDef.GetNamed`），L28 defName 字符串比较改为 def 引用比较。已编译通过。
- **说明**：`ThingDef.Named("DMSNF_Improved_Deep_Drill")` 与 `building.def.defName == "DMSNF_Improved_Deep_Drill"` 硬编码，def 改名会静默失效。应改用 DefOf 强类型引用。
- **代码链接**：`Source/DMSNF/ImprovedDeepDrill/WorkGiver_ImprovedDeepDrill.cs#L11-L28`

### CR-L11 | ✅ 已完成 | P0 | 模块：MechCharger | 类别：兼容/Harmony
- **标题**：`HarmonyPatches_MechCharger.TickPostfix` 依赖原版固定电量假设
- **备注**：2026-08-02 按保守方案修复：新增 `TickPrefix` 记录充电前电量，`TickPostfix` 用实测增量替代 `IsPowered ? VanillaChargePerTick : 0` 假设，数据无效时回退旧假设；不接管原方法。废料保持公式计算（原版满槽+容器空时重置归零，前后值实测会重复生成废料包）。已编译通过，待游戏内验证充电速率。Phase A 验收通过：2026-08-12 T-A5 L11 游戏内实测通过，充电速率在 ±5% 容差内。
- **说明**：通过 `desiredChargePerTick - vanillaChargePerTick` 计算 delta 并叠加。一旦原版逻辑变更（满电不加、按 rate 缩放），delta 计算偏差，可能电量回退或超充。建议改用 Prefix 完全接管。
- **代码链接**：`Source/DMSNF/MechCharger/HarmonyPatches_MechCharger.cs#L96-L104`

### CR-L12 | ✅ 已完成 | P0 | 模块：XML | 类别：逻辑
- **标题**：无条件替换 `TableMachining`/`FabricationBench`/`VFE_TableMachiningLarge` 的 thingClass
- **备注**：2026-08-02 修复：3 处 thingClass Replace（AutomatableVanilla 2 处 + VFEProduction 1 处）的 xpath 追加 `and modExtensions/li[@Class="DMS.NF.Retrofit.RetrofitWorkbenchProfile, DMSNF"]`，仅当本模组 profile 注入成功才替换 thingClass。XML 解析校验通过，待游戏内验证。Phase A 验收通过：2026-08-12 T-A5 L12 游戏内实测通过。
- **说明**：即使未安装改造组件也替换为 `Fortified.Building_WorkTableAutonomous`，依赖运行时 Harmony Patch 规避。可能导致未改造工作台行为异常。
- **代码链接**：`1.6/Patches/DMSNF_Patches_RetrofitableWorkbenches.AutomatableVanilla.xml#L61-L66`

### CR-L13 | ✅ 已完成 | P0 | 模块：XML | 类别：逻辑
- **标题**：`recipeUsers` 补丁假设目标节点已存在
- **备注**：2026-08-02 修复：8 处改为 `PatchOperationConditional` 双分支（match 无 recipeUsers 时整建节点 / nomatch 有节点时去重 Add li），目标 RecipeDef 无节点时不再静默失效。XML 解析校验通过，待游戏内验证。Phase A 验收通过：2026-08-12 T-A5 L13 游戏内实测通过。
- **说明**：所有 `PatchOperationAdd` 直接指向 `.../recipeUsers`，目标 RecipeDef 无该节点则静默不执行。应先用 `PatchOperationConditional` 确保节点存在。
- **代码链接**：`1.6/Patches/DMSNF_Patches_Recipes.xml#L5-L60`

### CR-L14 | ✅ 已完成 | P0 | 模块：XML | 类别：逻辑
- **标题**：`FT_ArcFurnace`/`FT_HeavyChem` 及多个 VFE 工作台缺少 modExtensions 存在性检查
- **备注**：2026-08-02 修复：FT_ArcFurnace/FT_HeavyChem 补齐与 FT_CitadelGenerator 一致的 modExtensions 创建 + profile li Add 去重谓词。**回归与二次修复**：实测日志报 `PatchOperationAdd(Defs/ThingDef[defName="FT_ArcFurnace" and not(modExtensions)]) failed`——RimWorld 的 `PatchOperationAdd` 空匹配会报错并中断 Sequence（对照原版源码校验），FT_ArcFurnace/FT_HeavyChem **原生已有 modExtensions**，裸守卫 Add 匹配不到。已改为 `PatchOperationConditional`（条件不满足时安全跳过；同文件 FT_CitadelGenerator 一并转换，Cinder 补丁同模式同步加固）。XML 解析校验通过，已重新部署，待游戏内验证。Phase A 验收通过：2026-08-12 T-A5 L14 游戏内实测通过。
- **说明**：无 modExtensions 节点时 `RetrofitWorkbenchProfile` 无法注入。应先用 Conditional 确保。
- **代码链接**：`1.6/Mods/Fortification Industrial - Citadel/Patches/DMSNF_Patches_RetrofitableWorkbenches.FortressCitadel.xml#L67-L78`

### CR-L15 | ✅ 已完成 | P0 | 模块：Retrofit | 类别：逻辑
- **标题**：`CompRetrofittable.PostDeSpawn` 对 `map` null 检查不一致
- **备注**：2026-08-02 修复：L156 `map.GetComponent<MapComponent_DMSNF>()` 包入 `if (map != null)` 统一判空。已编译通过。
- **说明**：L156 `map.GetComponent<MapComponent_DMSNF>()` 未判空，迷你化后销毁时 NRE。应对 `map` 统一判空。
- **代码链接**：`Source/DMSNF/Retrofit/Core/CompRetrofittable.cs#L149-L161`

### CR-L16 | ✅ 已完成 | P0 | 模块：Retrofit | 类别：逻辑
- **标题**：`OpenRetrofitMenu` 闭包捕获 `state` 快照
- **备注**：2026-08-02 修复：`FloatMenuOption` action 内重读 `RetrofitStates[retrofit]` 当前 state 再执行（`retrofit` 为 foreach 迭代变量，捕获安全）。已编译通过。
- **说明**：菜单停留期间另一小人完成 retrofit 安装/卸载，玩家点击仍按旧 state 走分支，可能误操作。应在 action 内重新读取 `RetrofitStates[retrofit]`。
- **代码链接**：`Source/DMSNF/Retrofit/Core/CompRetrofittable.cs#L316-L334`

---

## Major · 性能（P1）

### CR-P1 | ✅ 已完成 | P1 | 模块：ColonialOffice | 类别：性能
- **标题**：`ModLister.CheckRoyalty` 在每 Tick 热路径调用
- **说明**：DLC 未安装时每次拼接字符串+哈希查找。该属性通过 `SupportsMilitaryPayoutSplit` 在 `GameComponentTick` 中每 Tick 调用。应改用 `ModsConfig.RoyaltyIsActive` 或缓存。
- **代码链接**：`Source/DMSNF/ColonialOffice/Integration/ColonialOfficeRoyaltyIntegration.cs#L10-L11`
- **备注**：2026-08-02 修复：`IsRoyaltyActive` 改为 `ModsConfig.RoyaltyActive`（对照原版源码：ModsConfig.cs L81 为 `RoyaltyActive`，非 `RoyaltyIsActive`），O(1) 直读；保持 `ColonialOfficeRoyaltyIntegration` 统一门控入口，其余调用点零改动。已编译通过。

### CR-P2 | ✅ 已完成 | P1 | 模块：ColonialOffice | 类别：性能
- **标题**：CE 制作记录循环逐次字典操作+版本号递增
- **说明**：CE 弹药一次配方可产 500 发，500 次字典操作+500 次版本号递增，使指纹缓存失效。应批量更新后写回一次，仅递增一次版本号。
- **代码链接**：`Source/DMSNF/ColonialOffice/GameComponents/GameComponent_DMSNFColonialOfficeCraftingHistory.cs#L47-L87`
- **备注**：2026-08-02 修复：`RecordCrafted` 改为单次 `TryGetValue` + `rec.totalCrafted += count`（含 qualified/unqualified 分支 `+= count`）+ 一次写回 + 一次 `craftingVersion++`；同一批次 quality 单值，语义严格等价；存档格式不变。已编译通过。

### CR-P3 | ✅ 已完成 | P1 | 模块：ColonialOffice | 类别：性能
- **标题**：`QuotaPerUnitForDef` 每次遍历全部目录条目
- **说明**：在 `TuneToTargetAg` 调谐循环中放大为 O(条目数×物品数×迭代次数)，应构建 `Dictionary<string, float>` 缓存。
- **代码链接**：`Source/DMSNF/ColonialOffice/Procurement/ProcurementEconomy.cs#L52-L70`
- **备注**：2026-08-02 修复：新增 static 惰性缓存 `QuotaCache`（`Dictionary<string,float>` + `cachedQuotaCeActive` 指纹，照 MaterielCatalog.Offers 惰性重建模式），CE 激活态变化时同指纹失效；`QuotaPerUnitForDef` 先查缓存，miss 走原 BaseMarketValue fallback。已编译通过。

### CR-P4 | ✅ 已完成 | P1 | 模块：ColonialOffice | 类别：性能
- **标题**：`CommsTargetsFilter.ContractTrackerIsForDefName` 反射未缓存
- **说明**：每次通讯列表刷新对每个目标 `GetField`，应缓存 static readonly FieldInfo。
- **代码链接**：`Source/DMSNF/ColonialOffice/Integration/CommsTargetsFilter.cs#L73-L90`
- **备注**：2026-08-02 修复：`AccessTools.TypeByName(VefContractTrackerType)` 缓存 Type + 两个 static readonly FieldInfo（factionDef/hireable），方法内沿用 `?.` 语义；解析失败（VEF 未装/字段改名）时返回 false 保持「不过滤」语义。已编译通过。

### CR-P5 | ✅ 已完成 | P1 | 模块：Retrofit | 类别：性能
- **标题**：`Patch_CompRefuelable_FuelEfficiency` 全局拦截 `ConsumeFuel`
- **说明**：对所有 CompRefuelable 实例生效（含炉灶/篝火），每次 `GetComp<CompRetrofittable>`。可用静态 HashSet 过滤。
- **代码链接**：`Source/DMSNF/Retrofit/Harmony/HarmonyPatch_CompRefuelable_FuelEfficiency.cs#L33-L68`
- **备注**：2026-08-02 修复：惰性构建 `static HashSet<ThingDef>`（扫 DefDatabase 中 comps 含 `CompProperties_Retrofittable` 者，Def 加载后不可变、进程内构建一次），Prefix 在 `GetComp` 前短路非改装 Def。已编译通过。

---

## Major · 兼容（P1）

### CR-X1 | ✅ 已完成 | P1 | 模块：ColonialOffice | 类别：兼容/Harmony
- **标题**：`HarmonyPatch_Faction_TryOpenComms` Prefix 完全跳过原生方法
- **说明**：阻止其他 Mod 的 Postfix 依赖原生副作用（如 `lastTryOpenCommsTime`），社区最佳实践建议用 Postfix/Transpiler 或条件 Prefix。
- **代码链接**：`Source/DMSNF/ColonialOffice/Harmony/HarmonyPatch_Faction_TryOpenComms.cs#L10-L24`
- **备注**：2026-08-02 对照原版源码校验 `Faction.TryOpenComms`（RimWorld/Faction.cs L1219-1224）：仅 `new Dialog_Negotiation(...) + WindowStack.Add` 三行，**无 `lastTryOpenCommsTime` 副作用、无 CanTradeNow/Hidden 守卫**（调用方 `JobDriver_UseCommsConsole` 亦无守卫）。探索阶段假设不成立；DMS 分支以自研 `Dialog_DMSColonialOffice` 替换属有意设计，短路无副作用可丢失；补守卫反而会让 DMS 派系误走原版谈判框。**核验后判定当前实现合理，无需代码改动**。

### CR-X2 | ✅ 已完成 | P1 | 模块：Retrofit | 类别：兼容/Harmony
- **标题**：`TickCallBase.Prefix` 与 Fortified 脆弱耦合
- **备注**：2026-08-02 按保守方案处理：不改代码行为，为 Prefix 补充外部不变量文档（Fortified.Tick 不得调用 TickInterval，升级须回归验证产出速率，含可选 IL 检测建议）。
- **说明**：Prefix 调 `TickInterval(1)` 后 `return true` 放行 Fortified `Tick()`，依赖「Fortified.Tick 不调用 TickInterval」外部不变量。Fortified 更新后产出可能翻倍，无运行期检测。
- **代码链接**：`Source/DMSNF/Retrofit/Harmony/HarmonyPatches_Retrofit.cs#L174-L191`

### CR-X3 | ✅ 已完成 | P1 | 模块：XML | 类别：兼容
- **标题**：`DMS_Operate` 补丁缺少重复添加防护
- **说明**：同文件 `DMS_DoBill` 已用 `and not(...)` 防护，处理不一致。若其他模组已添加相同条目会重复。
- **代码链接**：`1.6/Patches/DMSNF_Patches_WorkGiverDef.xml#L5-L15`
- **备注**：2026-08-02 修复：`DMS_Operate` xpath 追加 6 项 or 链防重谓词（照同文件 `DMS_DoBill` 写法扩展），其他模组已添加同名条目时整段跳过。XML 解析校验通过。

### CR-X4 | ✅ 已完成 | P1 | 模块：About/XML | 类别：兼容
- **标题**：About.xml 与 LoadFolders packageId 大小写不一致
- **说明**：About.xml 用 `ceteam.combatextended`，LoadFolders 用 `CETeam.CombatExtended`。功能不受影响但风格不一。
- **代码链接**：`About/About.xml#L38`
- **备注**：2026-08-02 About.xml:38 统一为 PascalCase `CETeam.CombatExtended`，与 LoadFolders.xml:11 一致。

---

## Major · 结构（P1）

### CR-S1 | ✅ 已完成 | P1 | 模块：跨模块 | 类别：结构
- **标题**：`Properties/` 目录混装 AssemblyInfo 与 7 个 CompProperties 游戏逻辑类
- **备注**：2026-08-02 修复：6 个 `CompProperties_*.cs`（AutoMiner/FuelAndPowerSpawner/ImprovedDeepDrill/MagneticTape/PowerBuffer/ShieldEnergyBuffer）移入新建 `Source/DMSNF/CompProperties/`；`CompProperties_FoldableSolarArray` 随 CR-S5 移入 `FoldableSolarArray/`；`AssemblyInfo.cs` 保留 Properties/（恢复为纯程序集元数据）。namespace 均保持 `DMSNF`，类全名不变，XML 零影响；csproj `**\*.cs` 通配自动包含。已编译通过。
- **说明**：.NET 约定 Properties/ 专用于程序集元数据。应与对应 Comp 类共置，或集中到 `CompProperties/` 目录。
- **代码链接**：`Source/DMSNF/Properties/`

### CR-S2 | ✅ 已完成 | P1 | 模块：跨模块 | 类别：结构/命名空间
- **标题**：子目录命名空间使用不一致
- **说明**：MechCharger/ColonialOffice/SpaceLaunch 用子命名空间，Biological/Hediffs/ImprovedDeepDrill/Items 等平铺 DMSNF，开发者无法从目录预测命名空间。
- **代码链接**：`Source/DMSNF/Biological/Biological.cs#L10` vs `Source/DMSNF/MechCharger/HarmonyPatches_MechCharger.cs#L6`
- **备注**：2026-08-02 按「文档规范」方案处理：`Source/DMSNF/Docs/Implementation_Guide.md` 追加 §5 命名空间规范——新子目录一律 `DMSNF.<目录名>`；已平铺目录（AutoFacilities/Biological/CompProperties/FoldableSolarArray/Hediffs/ImprovedDeepDrill/Items/Security）保持现状不迁移（牵动 20+ XML 反射引用）；`DMS.NF.Retrofit` 为 DMS 母模组继承命名空间保持不动。零代码改动。

### CR-S3 | ✅ 已完成 | P1 | 模块：Biological | 类别：结构/命名
- **标题**：`Biological.cs` 类名 `DMSBiological`/`DMSBiological_weaponization` 不符合约定
- **说明**：项目其余 Comp 用 `Comp`/`Comp_` 前缀，CompProperties 用 `CompProperties_`；此处含下划线非 PascalCase。
- **代码链接**：`Source/DMSNF/Biological/Biological.cs#L15-L47`
- **备注**：2026-08-02 修复：`DMSBiological_weaponization`→`CompBiologicalWeaponization`、`DMSBiological`→`CompBiological`（同步 C# 5 处：类声明×2/构造/typeof/Props 转换 + XML 1 处：`1.6/Defs/Things_Weapon/Base.xml:40` 的 Class）。CompProperties 为 def 级对象不落档、`compClass` 为运行时绑定，旧存档无影响。文件改名 Biological.cs→CompBiological.cs 因环境路径权限未执行（csproj `**\*.cs` 通配不受影响）。已编译通过。

### CR-S4 | ✅ 已完成 | P1 | 模块：跨模块 | 类别：结构/命名
- **标题**：ThingComp 类 `Comp_` 前缀使用不统一
- **说明**：`Comp_ImprovedDeepDrill`/`Comp_AutoMiner`（带下划线）vs `CompPowerBuffer`/`CompFoldableSolarArray`（无下划线）vs `CompUsable_MagneticTape`（混合）。
- **代码链接**：`Source/DMSNF/ImprovedDeepDrill/Comp_ImprovedDeepDrill.cs#L8`
- **备注**：2026-08-02 修复：统一为无下划线 `Comp` 前缀——`Comp_ImprovedDeepDrill`→`CompImprovedDeepDrill`、`Comp_AutoMiner`→`CompAutoMiner`、`CompUsable_MagneticTape`→`CompUsableMagneticTape`、`CompUseEffect_MagneticTape`→`CompUseEffectMagneticTape`（成对统一）。同步 12 处 C# 引用（WorkGiver/JobDriver/CompProperties/HarmonyPatches/CompPowerBuffer）与 1 处 XML compClass（DMSNF_Item.xml:324）。ThingComp 经 `compClass=typeof(...)` 或 XML compClass 绑定、不落档，旧存档无影响。Grep 回归：1.6/ 下旧类名 0 残留（文档历史引用除外）。文件路径名保持不变（Comp_AutoMiner.cs 等）。已编译通过。

### CR-S5 | ✅ 已完成 | P1 | 模块：FoldableSolarArray | 类别：结构
- **标题**：`CompFoldableSolarArray.cs` 散落根目录，CompProperties 却在 Properties/
- **备注**：2026-08-02 修复：两文件移入新建 `Source/DMSNF/FoldableSolarArray/`；namespace 保持 `DMSNF`（XML 注释块中 `DMSNF.CompProperties_FoldableSolarArray` 引用，改名会破坏将来启用）。已编译通过。
- **说明**：相关文件被拆分两处，应建立 `FoldableSolarArray/` 目录共置。
- **代码链接**：`Source/DMSNF/CompFoldableSolarArray.cs`

### CR-S6 | ✅ 已完成 | P1 | 模块：跨模块 | 类别：结构/架构
- **标题**：`DMSNF_ModSettings`（根级）反向 `using DMSNF.ColonialOffice`
- **说明**：根级 ModSettings 引用子系统 `MaterielAllowanceTuning.DefaultRestockIntervalDays`，子系统常量应上移或回注。
- **代码链接**：`Source/DMSNF/DMSNF_ModSettings.cs#L1`
- **备注**：2026-08-02 修复：`internal static class MaterielAllowanceTuning`（调参门面）自 `ColonialOffice/Def/MaterielAllowanceTuningDef.cs` 上移根级新文件 `Source/DMSNF/MaterielAllowanceTuning.cs`（namespace `DMSNF`）；`MaterielAllowanceTuningDef`（Def 类，被 XML 引用）留在 `DMSNF.ColonialOffice` 不动；`DMSNF_ModSettings.cs` 移除反向 using（引用面仅该符号）；`MaterielAllowanceMath.cs` 已有 `using DMSNF` 零改动。XML 零影响（门面从不被 XML 引用）。已编译通过。

### CR-S7 | ✅ 已完成 | P1 | 模块：Retrofit | 类别：结构
- **标题**：`ModExtension_FuelEfficiency.cs` 混放 DefModExtension 与 Harmony Patch
- **备注**：2026-08-02 修复：拆分为 `Retrofit/Def/ModExtension_FuelEfficiency.cs`（namespace 保持 `DMS.NF.Retrofit`，供 XML 引用）+ `Retrofit/Harmony/HarmonyPatch_CompRefuelable_FuelEfficiency.cs`（namespace `DMS.NF.Retrofit.Harmony`）。已编译通过。
- **说明**：Retrofit 模块已按 Core/Def/Harmony/UI/Work 分目录，此处应拆分。
- **代码链接**：`Source/DMSNF/Retrofit/ModExtension_FuelEfficiency.cs#L1-L70`

---

## Major · 翻译（P3）

### CR-T1 | ✅ 已完成 | P3 | 模块：Languages | 类别：翻译完整性
- **标题**：ColonialOffice 中英文翻译键数不匹配
- **说明**：中文 665 键 vs 英文 649 键，差 16 键（全部为中文有、英文缺），英文用户界面可能缺翻译。16 键：Quota发放消息3条 / 开局配额场景2条 / 定居点申报与附属管理UI 11条。
- **代码链接**：`1.6/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml` vs `1.6/Languages/English/Keyed/DMSNF_ColonialOffice.xml`
- **备注**：2026-08-02 已通过 PowerShell XML 解析 + 过滤注释空白，生成 16 键差异清单（见本次修复报告）；按要求暂不自动写入英文文件，待人工提供 16 条英文翻译后再补充到 English/Keyed/DMSNF_ColonialOffice.xml。追踪项：TODO_ColonialOffice.md 新建 `EN-001`，翻译清单：`EN-001_Translation_Key_Gaps.md`（本目录，已归档）。2026-08-17 已补齐 16 键并实测确认：中英文均为 665 键，差值 0，CR-T1 关闭。

### CR-T2 | ✅ 已完成 | P3 | 模块：Languages | 类别：翻译完整性
- **标题**：MaterielCatalog 缺少 DefInjected 中文翻译
- **说明**：`DMSNF_MaterielCatalog.xml` 中 label 用英文，中文 DefInjected 缺失，中文用户看到英文标签。
- **代码链接**：`1.6/Defs/ColonialOffice/DMSNF_MaterielCatalog.xml`
- **备注**：2026-08-02 新建 `1.6/Languages/ChineseSimplified/DefInjected/DMSNF.ColonialOffice.MaterielCatalogEntryDef/DMSNF_MaterielCatalog.xml`，共 33 条 label 翻译。按人工提供的文案逐字写入并验收通过；WoolMuffalo 行修正为「雪牛毛」。

---

## Major · 文档同步（P3）

### CR-D1 | ✅ 已完成 | P3 | 模块：Docs | 类别：文档矛盾
- **标题**：历史交接文档（`ColonialOffice_NewChat_Handoff.md`，已删除）跑马灯默认开关自相矛盾
- **说明**：当时该文档第 245/285 行写「默认关」，第 80/257 行写「默认开」。代码 `DMSNF_ModSettings.cs:27,37` 实际为 `true`。
- **代码链接**：`Source/DMSNF/Docs/ColonialOffice_NewChat_Handoff.md:245,285`（历史路径，文件已删除）
- **备注**：2026-08-02 统一当时该文档两处（变更摘要表第 244 行「底栏跑马灯」描述、末次构建第 285 行记录）为「Mod 设置默认开」，与代码 colonialOfficeMarqueeEnabled=true 一致。UseDynamicDiplomaticRelations默认关的备注在同格内已明确区分。

### CR-D2 | ✅ 已完成 | P3 | 模块：Docs | 类别：TODO 过时
- **标题**：`TODO_WorldAndNarrative.md` WN-003 备注严重过时
- **说明**：备注说「业务逻辑未做」，但 CPCB 评定/合约征购/物资配给/支援服务/配额经济均已落地。
- **代码链接**：原 `Source/DMSNF/Docs/TODO_WorldAndNarrative.md:39-44`
- **备注**：随本次 TODO 重建解决（WN-003 迁入 TODO_ColonialOffice.md 为 CO-001，备注更正）。

### CR-D3 | ✅ 已完成 | P3 | 模块：Docs | 类别：TODO 过时
- **标题**：`TODO_WorldAndNarrative.md` WN-006 状态 Backlog 过时
- **说明**：标 Backlog，实际 `Page_QualificationNotice.cs` 已实现 CPCB 五档评定专页。
- **代码链接**：原 `Source/DMSNF/Docs/TODO_WorldAndNarrative.md:20-24`
- **备注**：随本次 TODO 重建解决（迁入 TODO_ColonialOffice.md 为 CO-003，状态改 Done）。

### CR-D4 | ✅ 已完成 | P3 | 模块：Docs | 类别：TODO 过时
- **标题**：`TODO_WorldAndNarrative.md` WN-007 状态 Backlog 过时
- **说明**：标 Backlog，实际征购 UI/穿梭机/离图结算链路完整。
- **代码链接**：原 `Source/DMSNF/Docs/TODO_WorldAndNarrative.md:25-29`
- **备注**：随本次 TODO 重建解决（迁入 TODO_ColonialOffice.md 为 CO-004，状态改 Done）。

### CR-D5 | ✅ 已完成 | P3 | 模块：Docs | 类别：TODO 过时
- **标题**：`TODO_SpaceLaunch.md` SL-007 备注过时
- **说明**：说「大型台特效尚未完成」，实际 `LaunchPadRadialBlastSpawner.SpawnLaunchpadLDiversionColumnSmokeTick` 已实现。
- **代码链接**：原 `Source/DMSNF/Docs/TODO_SpaceLaunch.md:13-16`
- **备注**：随本次 TODO 重建解决（TODO_SpaceLaunch.md 改名 TODO_SpaceProject.md，SL-007 状态改 Done）。

### CR-D6 | ✅ 已完成 | P3 | 模块：Docs | 类别：TODO 过时
- **标题**：`TODO_SpaceLaunch.md` SL-008 备注过时
- **说明**：说「四型号贴图仍未到位」，实际 SS/CZ/NG/ZQ 主体/返回舱/推进器贴图齐全。
- **代码链接**：原 `Source/DMSNF/Docs/TODO_SpaceLaunch.md:17-20`
- **备注**：随本次 TODO 重建解决（SL-008 状态改 Done）。

### CR-D7 | ✅ 已完成 | P3 | 模块：Docs | 类别：文档矛盾
- **标题**：`TransportPod...机制与实现.md` §12.1 与 §12.9.1 矛盾
- **说明**：§12.1 原写「仍为原版 Building」，§12.9.1 写 `Building_DMSNFLaunchpadL`，代码实际为后者。
- **代码链接**：`Source/DMSNF/Docs/TransportPod,Shuttle,DMSNF_Rockets机制与实现.md:259`
- **备注**：2026-08-02 §12.1 DMSNF_LaunchpadL 行更正为 `thingClass 为 Building_DMSNFLaunchpadL（实现 INotifyLaunchableLaunch，大型台台心点火 + 两侧导流槽柱状烟特效）`，与 Def XML（thingClass=Building_DMSNFLaunchpadL）和 C# 类定义一致。

### CR-D8 | ✅ 已完成 | P3 | 模块：Docs | 类别：TODO 不同步
- **标题**：主表 TODO.md 与分表 TODO_Retrofit 不同步
- **说明**：主表「最近完成」未列 RT-005/RT-006；「现在在做什么」未提 RT-007。
- **代码链接**：原 `TODO.md:47-55`
- **备注**：随本次 TODO 重建解决（主表 TODO.md 已补入 RT-005/RT-006/RT-007）。

---

## Minor（P1~P3）

### CR-M1 | ✅ 已完成 | P2 | 模块：ColonialOffice | 类别：兼容
- **标题**：`ColonialOfficeSupportPermitBridge` 反射 FieldInfo 无 null 检查
- **说明**：`AccessTools.Field` 返回 null 时 `SetValue` 抛 NRE。应加 null 校验。
- **代码链接**：`Source/DMSNF/ColonialOffice/Support/ColonialOfficeSupportPermitBridge.cs#L19-L22`
- **备注**：2026-08-02 修复：`SetupAirSupportTargeting` 改为返回 bool，入口集中判空 4 个 FieldInfo（TargetedCaller/Map/Free/Params），任一 null 时 `Log.Warning` 并中止；`TryBeginFireSupport` 检查返回值并向 reasons 追加阻塞原因（复用 PermitMissing 文案）。已编译通过。

### CR-M2 | ✅ 已完成 | P3 | 模块：ColonialOffice | 类别：兼容
- **标题**：`HarmonyPatch_GenRecipe_RecordCraftedItem` 用字符串而非 nameof
- **说明**：`[HarmonyPatch(typeof(GenRecipe), "PostProcessProduct")]` 硬编码字符串，RimWorld 重命名时编译期不报错。
- **代码链接**：`Source/DMSNF/ColonialOffice/Harmony/HarmonyPatch_GenRecipe_RecordCraftedItem.cs#L13`
- **备注**：2026-08-02 核验后判定 nameof 不可用：原版 `GenRecipe.PostProcessProduct` 为 **private static** 方法（对照原版源码 Verse/GenRecipe.cs L79），csc 实测 nameof 引用 private 成员报 CS0122 不可访问。保持字符串 patch（Harmony 对 private 方法的标准写法），补充注释说明原因。已编译通过。

### CR-M3 | ✅ 已完成 | P3 | 模块：ColonialOffice | 类别：注释
- **标题**：`ColonialOfficeFireSupportEffectUtility` 硬编码 DMS Core 效果参数
- **说明**：迫击炮/炮兵效果行散布半径、连发数等硬编码，注释标注「来自 DMS Core AirSupport.xml」，DMS Core 更新时不同步。
- **代码链接**：`Source/DMSNF/ColonialOffice/Support/ColonialOfficeFireSupportEffectUtility.cs#L58-L82`
- **备注**：2026-08-02 修复：14 个效果参数提取为命名常量（Mortar*/Artillery* 前缀，含散布半径/连发次数/弹数/延迟区间/连发间隔），保留「来自 DMS Core AirSupport.xml」注释，DMS Core 更新时集中维护。数值不变，行为零变化。已编译通过。

### CR-M4 | ✅ 已完成 | P3 | 模块：ColonialOffice | 类别：注释
- **标题**：`GetMutualEnemiesOnMap` 方法名与逻辑相反
- **说明**：方法名为「获取共同敌人」，实际筛选的是「对玩家敌对但盟友不敌对」的派系。
- **代码链接**：`Source/DMSNF/ColonialOffice/Support/ColonialOfficeMilitaryAidUtility.cs#L302-L322`
- **备注**：2026-08-02 按约定「仅做文本任务，不改代码逻辑」，为方法补充完整 XML 文档注释（summary + 2 param + returns），明确说明：方法名与实际筛选逻辑相反（MutualEnemies名存实亡）、调用场景（NeedsMutualEnemyConfirm 敌对确认）、保留方法名不改避免影响引用处。方法签名/实现代码未改动。

### CR-M5 | ✅ 已完成 | P2 | 模块：ColonialOffice | 类别：逻辑
- **标题**：`CommissionBoard.MapFromTileOrFallback` 未 null 检查 `Find.Maps`
- **说明**：与同项目其他方法不一致，极端初始化时序下可能 NRE。
- **代码链接**：`Source/DMSNF/ColonialOffice/Commission/CommissionBoard.cs#L625-L640`
- **备注**：2026-08-02 修复：方法开头加 `if (Find.Maps == null) return Find.AnyPlayerHomeMap ?? Find.CurrentMap;`（照 ColonialOfficeColonyScopeUtility 判空风格）。已编译通过。

### CR-M6 | ✅ 已完成 | P2 | 模块：ColonialOffice | 类别：注释
- **标题**：`ColonialOfficeCaravanRequestUtility` 硬编码冷却 240000
- **说明**：魔法数字（=10 天），应定义为常量。
- **代码链接**：`Source/DMSNF/ColonialOffice/Support/ColonialOfficeCaravanRequestUtility.cs#L38`
- **备注**：2026-08-02 修复：定义 3 个常量 `TraderRequestCooldownTicks`/`TraderArrivalDelayTicks`/`TraderArrivalExpiryTicks`（均基于 `GenDate.TicksPerDay`，与原版 `FactionDialogMaker.RequestTraderOption` 对齐），L38 冷却与 L137 到达/过期窗口一并替换。原说明「=10 天」为误记，实为 4 天（240000 tick = TicksPerDay×4）。已编译通过。

### CR-M7 | ✅ 已完成 | P2 | 模块：ColonialOffice | 类别：结构
- **标题**：`ProcurementContractGenerator`/`MaterielAllowanceMath` 每行间空行过多
- **备注**：2026-08-02 修复：`ProcurementContractGenerator.cs` 空行 185→按「块间单空行」规则收敛（330 行→168 行），保留 using 组间/方法间/语句块间单个空行。`MaterielAllowanceMath.cs` 同模式本次未处理。已编译通过。
- **说明**：329 行中约一半是空行，不符合 C# 惯例，增加 diff 噪声。
- **代码链接**：`Source/DMSNF/ColonialOffice/Procurement/ProcurementContractGenerator.cs`

### CR-M8 | ✅ 已完成 | P1 | 模块：AutoFacilities | 类别：性能
- **标题**：`CompPowerBuffer.CompTick` 每 tick `TryGetComp` 未缓存
- **说明**：应在 PostSpawnSetup 缓存（参考 `CompShieldEnergyBuffer`）。
- **代码链接**：`Source/DMSNF/AutoFacilities/CompPowerBuffer.cs#L106-L116`
- **备注**：2026-08-02 修复：新增 `_powerTrader` 字段，`PostSpawnSetup` 缓存 + 调用点 null 兜底（照 CompShieldEnergyBuffer 模式）；`CompTick`/`ReceiveCompSignal`/`RefreshPowerOutputImmediate`/`CompInspectStringExtra`/`LogFacilitySnapshot` 全部改读字段，删除冗余局部变量。已编译通过。

### CR-M9 | ✅ 已完成 | P1 | 模块：AutoFacilities | 类别：性能
- **标题**：`Building_AutoFacilityBuffered.DrawAt` 每帧 `GetComp`
- **说明**：应缓存到字段（参考 `Building_RetrofittableBase`）。
- **代码链接**：`Source/DMSNF/AutoFacilities/Building_AutoFacilityBuffered.cs#L21-L30`
- **备注**：2026-08-02 修复：新增 `bufferComp` 字段，`SpawnSetup` 覆写缓存（照 Building_RetrofittableBase 模式）；`DrawAt` 读字段，缓存为空时回退一次 `GetComp` 兜底读档/重建时序。已编译通过。

### CR-M10 | ✅ 已完成 | P2 | 模块：SpaceLaunch | 类别：逻辑
- **标题**：`RocketReturnedRebuildPatch` `Get(path,true) ?? BadTex` 冗余且污染日志
- **说明**：`reportFailure=true` 时缺失纹理会 `Log.Error` 并返回 BadTex，`??` 永不命中。应改为 `Get(path, false)`。
- **代码链接**：`Source/DMSNF/SpaceLaunch/LaunchPad/Patches/RocketReturnedRebuildPatch.cs#L47-L73`
- **备注**：2026-08-02 修复：`ContentFinder<Texture2D>.Get("UI/Commands/LaunchReport", true)` → `Get(path, false)`（与同文件取消按钮写法一致），缺失时不再记日志、`?? BadTex` 兜底逻辑不变。已编译通过。

### CR-M11 | ✅ 已完成 | P3 | 模块：SpaceLaunch | 类别：拼写
- **标题**：`DiversionChannelRepresentativeCell` 参数名 `fifteenAlongX` 与实参 `longAlongX` 不符
- **说明**：形参命名误导，应改名 `longAlongX`。
- **代码链接**：`Source/DMSNF/SpaceLaunch/LaunchPad/LaunchPadRadialBlastSpawner.cs#L384-L396`
- **备注**：2026-08-02 修复：形参 `fifteenAlongX` → `longAlongX`（唯一调用点 L265/L266 实参语义即 longAlongX），纯重命名。已编译通过。

### CR-M12 | ✅ 已完成 | P3 | 模块：SpaceLaunch | 类别：拼写
- **标题**：SpaceLaunch `Launchpad` vs `LaunchPad` 大小写三种拼写
- **说明**：类名 `LaunchPadRadialBlastSpawner`（LaunchPad）vs 常量 `LaunchpadSmallGroundSmokeDurationTicks`（Launchpad）vs 建筑 `Building_DMSNFLaunchpadL`（Launchpad）。建议统一为 `LaunchPad`。
- **代码链接**：`Source/DMSNF/SpaceLaunch/LaunchPad/LaunchPadRadialBlastSpawner.cs#L11-L15`
- **备注**：2026-08-02 按「小范围统一」方案：`LaunchPadRadialBlastSpawner.cs` 内部 15 个常量/方法名（`Launchpad*`→`LaunchPad*`，含 `SpawnCenterBurstLaunchpadS/L`、`SpawnLaunchpadSmallGroundSmokeTick`、`TryGetLaunchpadLDiversionChannelCells`、`SpawnLaunchpadLDiversionColumnSmokeTick`、`ThrowLaunchpadLChannelSmokeFleck`）+ `MapComponent_DMSNFLaunchBlastFX.cs` 7 处引用同步。**未动**：`"DMSNF_LaunchpadS/L"` defName 字符串（存档/跨模组内容 ID）、翻译 key、类名 `Building_DMSNFLaunchpadS/L`（牵动 XML thingClass）、BlastWave 私有字段名。已编译通过。

### CR-M13 | ✅ 已完成 | P2 | 模块：Biological | 类别：日志
- **标题**：`Biological.cs` `PostSpawnSetup` Log.Message 未受 DevMode 限制
- **说明**：每次建造/部署生化反应器时输出到控制台，未用 `Prefs.DevMode` 过滤。
- **代码链接**：`Source/DMSNF/Biological/Biological.cs#L239-L243`
- **备注**：2026-08-02 修复：`PostSpawnSetup` 的 `Log.Message` 包入 `Prefs.DevMode` 门控（照同文件 CompInspectStringExtra/PostDrawExtraSelectionOverlays 既有门控范本）。纯日志行为。已编译通过。

### CR-M14 | ✅ 已完成 | P3 | 模块：ImprovedDeepDrill | 类别：注释
- **标题**：`Comp_ImprovedDeepDrill` 魔法数 21 未注释
- **说明**：`for (int i = 0; i < 21; i++)` 遍历 `GenRadial.RadialPattern` 前 21 项，无注释说明为何取 21。
- **代码链接**：`Source/DMSNF/ImprovedDeepDrill/Comp_ImprovedDeepDrill.cs#L99-L110`
- **备注**：2026-08-02 修复：定义常量 `NeighborScanRadiusCells = 21` + 注释「RadialPattern 前 21 项 = 平方距离 ≤5 的格子（半径 2 格菱形），与原版 CompDeepDrill 一致」；循环读常量。纯常量提取，零行为影响（不落档）。已编译通过。

### CR-M15 | ✅ 已完成 | P2 | 模块：ImprovedDeepDrill | 类别：逻辑/SaveGame
- **标题**：`Comp_ImprovedDeepDrill.PostExposeData` Scribe 默认值与字段初始化不一致
- **说明**：字段初始化 `lastUsedTick = -99999`，但 Scribe 默认值用 0。语义不一致。
- **代码链接**：`Source/DMSNF/ImprovedDeepDrill/Comp_ImprovedDeepDrill.cs#L13`
- **备注**：2026-08-02 修复：定义常量 `NeverUsedTick = -99999`，字段初始化 / Scribe 默认值 / PostDeSpawn 重置三处统一引用。Scribe 默认值仅键缺失时生效，旧存档不受影响；读档早期 `UsedLastTick()` 不再误报。已编译通过。

### CR-M16 | ✅ 已完成 | P2 | 模块：FoldableSolarArray | 类别：逻辑
- **标题**：`CompFoldableSolarArray.TryToggle` 两处空 catch 静默吞异常
- **说明**：应至少 `Log.Warning` 一次。
- **代码链接**：`Source/DMSNF/FoldableSolarArray/CompFoldableSolarArray.cs#L110-L120`
- **备注**：2026-08-02 修复：3 处空 catch（主分支 SetFaction / ApplyHpPct 内 HitPoints / 回滚分支 SetFaction）补 `Log.Warning`（`[DMSNF] FoldableSolarArray: ... failed: {ex}`），保留现有忽略/回滚行为，仅增可观测性。已编译通过。

### CR-M17 | ✅ 已完成 | P2 | 模块：MechCharger | 类别：兼容
- **标题**：`HarmonyPatches_MechCharger` 静态构造 FieldInfo null 静默跳过
- **说明**：`AccessTools.Method` 返回 null 时 patch 被静默跳过，无任何日志。应加 `Log.Warning`。
- **代码链接**：`Source/DMSNF/MechCharger/HarmonyPatches_MechCharger.cs#L20-L29`
- **备注**：2026-08-02 修复：`tickMethod`/`canChargeMethod` 解析判空补 `else` 分支 `Log.Warning`（FieldRef 部分 L41-49 此前已修复，未动）。已编译通过。

### CR-M18 | ⚪ 已废弃 | P2 | 模块：Hediffs | 类别：逻辑
- **标题**：`HediffComp_GiveHediffsInRangeMech` `ticksToDisappear` 硬编码 5
- **说明**：5 tick ≈ 0.08 秒，源 pawn 一旦停止 tick hediff 立刻消失。应放到 Props 中可配置。
- **代码链接**：`Source/DMSNF/Hediffs/HediffComp_GiveHediffsInRangeMech.cs#L61-L69`
- **备注**：2026-08-02 按废弃处理：全库（含 1.6/ XML）核验该 Comp **零装配引用**，疑似孤儿/死代码（该文件为原版 `HediffComp_GiveHediffsInRange` 逐字拷贝改造，原版类 `HediffCompProperties_GiveHediffsInRange` 无 ticksToDisappear 字段）。如需启用再议 Props 化。不改代码。

---

## 其他 Minor（未单独编号，归并记录）

以下为审查中发现但未单独编号的细微问题，可在处理同类问题时一并解决（涉及已删除模块的条目已随 `NF-4`～`NF-7` 移除）：

- `DMSNF_Mod.cs` 用 tab 缩进，与项目多数 .cs 用 4 空格不一致
- `Libs/Unity/` 同时引用 `UnityEngine.dll`（单体）与三个 Module DLL，潜在类型二义性警告
- XML 补丁 `tickerType` 的 Add + Replace 操作冗余
- XML 补丁 `Brewery` 与其他工作台的 comps 处理方式不一致
- `Mods/` 目录命名风格不一致：`Fortifications - Industrial` vs `Fortification Industrial - Citadel`
- 原版发电机被添加 Retrofittable 改造能力（`WoodFiredGenerator`/`ChemfuelPoweredGenerator`），需确认设计意图
- `TODO_WorldAndNarrative.md` WN-005 引用「§6-A」但 ColonialOffice.md 仅 §6，无 §6-A（随本次重建迁入 CO-002 时更正）
